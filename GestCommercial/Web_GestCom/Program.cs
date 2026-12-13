using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Web_GestCom.Auth;
using Web_GestCom.Components;
using Web_GestCom.Data;
using Web_GestCom.Data.Models;
using Web_GestCom.Services;

var builder = WebApplication.CreateBuilder(args);

// EF Core, and every service shared with GestCom_Desktop's AppHost.cs — see
// AddGestComServices's own doc comment for what's shared vs. host-specific.
builder.Services.AddGestComServices(builder.Configuration.GetConnectionString("DefaultConnection"));

// X-Forwarded-For / X-Forwarded-Proto de nginx-proxy — voir Auth/ProxyDeConfiance.cs.
builder.Services.AddProxyDeConfiance();

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath       = "/compte/connexion";
        options.LogoutPath      = "/compte/deconnexion";
        // Must NOT be the login page: AccessDeniedPath fires for an authenticated user who lacks
        // the required role/policy, and Connexion's own OnGet redirects an authenticated user
        // straight back to ReturnUrl — pointing both paths at the same page created an infinite
        // redirect loop (ERR_TOO_MANY_REDIRECTS) on every Roles-restricted page for a logged-in
        // user without the right role.
        options.AccessDeniedPath = "/compte/acces-refuse";
        options.ExpireTimeSpan  = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        // Hors développement, le cookie de session ne part jamais en clair, même si le proxy
        // oubliait X-Forwarded-Proto. En développement (profil http) il suit le schéma de la requête.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var principal = context.Principal;
                if (principal is null)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var userId = principal.GetUserId();
                if (!userId.HasValue)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                await using var scope = context.HttpContext.RequestServices.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var user = await db.Utilisateurs
                    .AsNoTracking()
                    .Where(u => u.Id == userId.Value)
                    .Select(u => new
                    {
                        u.Actif,
                        u.CompanyId,
                        u.IsSuperAdmin,
                        u.SecurityStamp,
                        u.PermissionsVersion,
                        PrimaryRoleName = u.UserRoles
                            .Where(ur => ur.Role != null)
                            .OrderBy(ur => ur.Role!.CompanyId == null ? 0 : 1)
                            .Select(ur => ur.Role!.Name)
                            .FirstOrDefault()
                    })
                    .FirstOrDefaultAsync();

                if (user is null || !user.Actif)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var claimStamp = principal.GetSecurityStamp();
                var claimPermVersion = principal.GetPermissionsVersion();
                var claimCompanyId = principal.GetCompanyId();

                var expectedRole = user.IsSuperAdmin
                    ? RoleNameMapper.SuperAdmin
                    : RoleNameMapper.NormalizeKnownRoleName(user.PrimaryRoleName);

                var roleMismatch = !principal.IsInRole(expectedRole);
                var stampMismatch = string.IsNullOrWhiteSpace(claimStamp) ||
                                    !string.Equals(claimStamp, user.SecurityStamp, StringComparison.Ordinal);
                var permissionVersionMismatch = !claimPermVersion.HasValue || claimPermVersion.Value != user.PermissionsVersion;
                var tenantMismatch = user.IsSuperAdmin
                    ? claimCompanyId.HasValue
                    : !user.CompanyId.HasValue || claimCompanyId != user.CompanyId;

                if (roleMismatch || stampMismatch || permissionVersionMismatch || tenantMismatch)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });
builder.Services.AddMemoryCache();
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IExecutionContext, HttpExecutionContext>();
builder.Services.Configure<LoginProtectionOptions>(builder.Configuration.GetSection("Security:LoginProtection"));

// Email — Brevo si une clé API est configurée (user-secrets en dev, variable d'environnement
// Email__BrevoApiKey en prod, jamais dans un fichier suivi par git), sinon transport no-op qui logue.
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<TarifsOptions>(builder.Configuration.GetSection("Tarifs"));
var emailProvider = builder.Configuration["Email:Provider"];
if (string.Equals(emailProvider, "Brevo", StringComparison.OrdinalIgnoreCase)
    && !string.IsNullOrWhiteSpace(builder.Configuration["Email:BrevoApiKey"]))
{
    builder.Services.AddHttpClient<IEmailTransport, BrevoEmailTransport>();
}
else
{
    builder.Services.AddSingleton<IEmailTransport, NoOpEmailTransport>();
}

// RBAC — host-specific implementation; PermissionService/FeatureFlagService came from AddGestComServices above.
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler,          PermissionAuthorizationHandler>();
builder.Services.AddScoped<IClaimsTransformation,          PermissionClaimsTransformation>();

// RazorPages (for Login/Logout pages)
builder.Services.AddRazorPages();

// Host-specific current-user implementation; everything else came from AddGestComServices above.
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Blazor
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// French culture
var frCulture = new System.Globalization.CultureInfo("fr-FR");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture   = frCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = frCulture;

var app = builder.Build();

// Create tables via raw SQL + seed data at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Create auth tables via raw SQL if not yet in migrations
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'utilisateurs')
        BEGIN
            CREATE TABLE utilisateurs (
                id_utilisateur           INT IDENTITY(1,1) PRIMARY KEY,
                login_utilisateur        NVARCHAR(50)  NOT NULL,
                passwordhash_utilisateur NVARCHAR(255) NOT NULL,
                prenom_utilisateur       NVARCHAR(50)  NOT NULL,
                nom_utilisateur          NVARCHAR(50)  NOT NULL,
                email_utilisateur        NVARCHAR(100) NULL,
                role_utilisateur         NVARCHAR(20)  NOT NULL DEFAULT 'Employé',
                actif_utilisateur        BIT           NOT NULL DEFAULT 1,
                datecreation_utilisateur DATETIME2     NOT NULL DEFAULT GETDATE(),
                is_superadmin_utilisateur BIT          NOT NULL DEFAULT 0,
                securitystamp_utilisateur NVARCHAR(64) NOT NULL DEFAULT CONVERT(NVARCHAR(64), NEWID()),
                permissionsversion_utilisateur INT     NOT NULL DEFAULT 1
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'journalactivite')
        BEGIN
            CREATE TABLE journalactivite (
                id_journal           INT IDENTITY(1,1) PRIMARY KEY,
                login_journal        NVARCHAR(50)  NOT NULL,
                action_journal       NVARCHAR(100) NOT NULL,
                entite_journal       NVARCHAR(50)  NOT NULL,
                codeentite_journal   NVARCHAR(50)  NULL,
                dateheure_journal    DATETIME2     NOT NULL DEFAULT GETDATE(),
                detail_journal       NVARCHAR(255) NULL,
                company_id_journal   INT NULL
            )
        END
        """);

    // ── RBAC tables ────────────────────────────────────────────────────────
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'company')
        BEGIN
            CREATE TABLE company (
                id_company         INT IDENTITY(1,1) PRIMARY KEY,
                name_company       NVARCHAR(100) NOT NULL,
                slug_company       NVARCHAR(50)  NULL,
                plan_company       NVARCHAR(50)  NOT NULL DEFAULT 'Standard',
                settings_company   NVARCHAR(MAX) NULL,
                max_admins_company   INT NULL,
                max_managers_company INT NULL,
                max_employes_company INT NULL
            )
        END
        """);

    // Quotas de comptes par rôle, par entreprise (libre-service Admin, illimité si NULL) — ajoutés
    // après coup, idempotent pour les bases déjà déployées.
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'company' AND COLUMN_NAME = 'max_admins_company'
        )
        BEGIN
            ALTER TABLE company ADD max_admins_company INT NULL
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'company' AND COLUMN_NAME = 'max_managers_company'
        )
        BEGIN
            ALTER TABLE company ADD max_managers_company INT NULL
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'company' AND COLUMN_NAME = 'max_employes_company'
        )
        BEGIN
            ALTER TABLE company ADD max_employes_company INT NULL
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'app_role')
        BEGIN
            CREATE TABLE app_role (
                id_role         INT IDENTITY(1,1) PRIMARY KEY,
                name_role       NVARCHAR(100) NOT NULL,
                company_id_role INT NULL REFERENCES company(id_company)
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'permission')
        BEGIN
            CREATE TABLE permission (
                id_permission      INT IDENTITY(1,1) PRIMARY KEY,
                feature_permission NVARCHAR(100) NOT NULL,
                action_permission  NVARCHAR(50)  NOT NULL
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'user_role')
        BEGIN
            CREATE TABLE user_role (
                user_id INT NOT NULL REFERENCES utilisateurs(id_utilisateur),
                role_id INT NOT NULL REFERENCES app_role(id_role),
                PRIMARY KEY (user_id, role_id)
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'role_permission')
        BEGIN
            CREATE TABLE role_permission (
                role_id       INT NOT NULL REFERENCES app_role(id_role),
                permission_id INT NOT NULL REFERENCES permission(id_permission),
                PRIMARY KEY (role_id, permission_id)
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'feature_flag')
        BEGIN
            CREATE TABLE feature_flag (
                id_feature_flag   INT IDENTITY(1,1) PRIMARY KEY,
                company_id_flag   INT NOT NULL REFERENCES company(id_company),
                feature_name_flag NVARCHAR(100) NOT NULL,
                is_enabled_flag   BIT NOT NULL DEFAULT 1
            )
        END
        """);

    // SuperAdmin platform-integration storage (Clés d'API / Webhooks) — management pages only,
    // no functional REST API or webhook-delivery mechanism is wired to these tables.
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'api_key')
        BEGIN
            CREATE TABLE api_key (
                id_api_key            INT IDENTITY(1,1) PRIMARY KEY,
                name_api_key          NVARCHAR(150) NOT NULL,
                value_api_key         NVARCHAR(255) NOT NULL,
                company_id_api_key    INT NULL REFERENCES company(id_company),
                active_api_key        BIT NOT NULL DEFAULT 1,
                date_creation_api_key DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
            )
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'webhook')
        BEGIN
            CREATE TABLE webhook (
                id_webhook            INT IDENTITY(1,1) PRIMARY KEY,
                name_webhook          NVARCHAR(150) NOT NULL,
                url_webhook           NVARCHAR(500) NOT NULL,
                event_webhook         NVARCHAR(100) NULL,
                company_id_webhook    INT NULL REFERENCES company(id_company),
                active_webhook        BIT NOT NULL DEFAULT 1,
                date_creation_webhook DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
            )
        END
        """);

    // Demandes d'abonnement soumises depuis la page publique des tarifs — suivi manuel par le
    // SuperAdmin, aucune passerelle de paiement réelle branchée (voir TODO.md, section Paiement).
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'abonnement')
        BEGIN
            CREATE TABLE abonnement (
                id_abonnement            INT IDENTITY(1,1) PRIMARY KEY,
                nom_entreprise_abonnement    NVARCHAR(200) NOT NULL,
                nom_contact_abonnement       NVARCHAR(150) NOT NULL,
                email_contact_abonnement     NVARCHAR(150) NOT NULL,
                telephone_contact_abonnement NVARCHAR(30) NULL,
                plan_abonnement              NVARCHAR(50) NOT NULL,
                mode_paiement_abonnement     NVARCHAR(50) NULL,
                message_abonnement           NVARCHAR(1000) NULL,
                statut_abonnement            NVARCHAR(30) NOT NULL DEFAULT 'EnAttente',
                date_demande_abonnement      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                date_debut_abonnement        DATETIME2 NULL,
                date_echeance_abonnement     DATETIME2 NULL,
                date_traitement_abonnement   DATETIME2 NULL,
                notes_admin_abonnement       NVARCHAR(1000) NULL,
                company_id_abonnement        INT NULL REFERENCES company(id_company)
            )
        END
        """);

    // Tarifs (GESTCOM_Amelioration_Tarifs.md) : cycle de facturation + code promo + prix figés sur
    // chaque demande. Colonnes ajoutées une à une pour rester rejouable sur une base existante.
    db.Database.ExecuteSqlRaw("""
        IF COL_LENGTH('abonnement', 'cycle_facturation_abonnement') IS NULL
            ALTER TABLE abonnement ADD cycle_facturation_abonnement NVARCHAR(10) NOT NULL
                CONSTRAINT DF_abonnement_cycle_facturation DEFAULT 'Annuel';
        IF COL_LENGTH('abonnement', 'code_promo_abonnement') IS NULL
            ALTER TABLE abonnement ADD code_promo_abonnement NVARCHAR(50) NULL;
        IF COL_LENGTH('abonnement', 'prix_catalogue_abonnement') IS NULL
            ALTER TABLE abonnement ADD prix_catalogue_abonnement FLOAT NULL;
        IF COL_LENGTH('abonnement', 'prix_applique_abonnement') IS NULL
            ALTER TABLE abonnement ADD prix_applique_abonnement FLOAT NULL;
        IF COL_LENGTH('abonnement', 'date_relance_abonnement') IS NULL
            ALTER TABLE abonnement ADD date_relance_abonnement DATETIME2 NULL;
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'code_promo')
        BEGIN
            CREATE TABLE code_promo (
                id_codepromo               INT IDENTITY(1,1) PRIMARY KEY,
                code_codepromo             NVARCHAR(50) NOT NULL UNIQUE,
                libelle_codepromo          NVARCHAR(200) NOT NULL,
                pourcentage_codepromo      FLOAT NOT NULL,
                max_utilisations_codepromo INT NOT NULL,
                date_expiration_codepromo  DATETIME2 NULL,
                permanent_codepromo        BIT NOT NULL DEFAULT 0
            )
        END
        """);

    // L'offre de lancement "Clients Fondateurs" (-35 %) a été retirée le 2026-10-08 : le code n'est
    // plus créé, et celui déjà présent dans une base existante est expiré pour qu'il ne puisse plus
    // être appliqué (la ligne est conservée pour l'historique des demandes qui l'ont utilisé).
    db.Database.ExecuteSqlRaw("""
        UPDATE code_promo SET date_expiration_codepromo = '2026-10-08T00:00:00'
        WHERE code_codepromo = 'FONDATEUR2026'
          AND (date_expiration_codepromo IS NULL OR date_expiration_codepromo > '2026-10-08T00:00:00');
        """);

    // Add company_id column to utilisateurs if missing
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'utilisateurs' AND COLUMN_NAME = 'company_id_utilisateur'
        )
        BEGIN
            ALTER TABLE utilisateurs ADD company_id_utilisateur INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'journalactivite' AND COLUMN_NAME = 'company_id_journal'
        )
        BEGIN
            ALTER TABLE journalactivite ADD company_id_journal INT NULL
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'client' AND COLUMN_NAME = 'company_id_client'
        )
        BEGIN
            ALTER TABLE client ADD company_id_client INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'fournisseur' AND COLUMN_NAME = 'company_id_fournisseur'
        )
        BEGIN
            ALTER TABLE fournisseur ADD company_id_fournisseur INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'produit' AND COLUMN_NAME = 'company_id_produit'
        )
        BEGIN
            ALTER TABLE produit ADD company_id_produit INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'devisClient' AND COLUMN_NAME = 'company_id_devis'
        )
        BEGIN
            ALTER TABLE devisClient ADD company_id_devis INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'commandevente' AND COLUMN_NAME = 'company_id_commandevente'
        )
        BEGIN
            ALTER TABLE commandevente ADD company_id_commandevente INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'bonlivraison' AND COLUMN_NAME = 'company_id_bonlivraison'
        )
        BEGIN
            ALTER TABLE bonlivraison ADD company_id_bonlivraison INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'factureclient' AND COLUMN_NAME = 'company_id_factureclient'
        )
        BEGIN
            ALTER TABLE factureclient ADD company_id_factureclient INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'commandeachat' AND COLUMN_NAME = 'company_id_commandeachat'
        )
        BEGIN
            ALTER TABLE commandeachat ADD company_id_commandeachat INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'bonreception' AND COLUMN_NAME = 'company_id_bonreception'
        )
        BEGIN
            ALTER TABLE bonreception ADD company_id_bonreception INT NULL REFERENCES company(id_company)
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'facturefournisseur' AND COLUMN_NAME = 'company_id_facturefournisseur'
        )
        BEGIN
            ALTER TABLE facturefournisseur ADD company_id_facturefournisseur INT NULL REFERENCES company(id_company)
        END
        """);

    // Retenue à la source (Web_GestCom/TODO.md, section "Retenues à la source").
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'factureclient' AND COLUMN_NAME = 'retenue_factureclient'
        )
        BEGIN
            ALTER TABLE factureclient ADD retenue_factureclient FLOAT NOT NULL DEFAULT 0
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'facturefournisseur' AND COLUMN_NAME = 'retenue_facturefournisseur'
        )
        BEGIN
            ALTER TABLE facturefournisseur ADD retenue_facturefournisseur FLOAT NOT NULL DEFAULT 0
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'utilisateurs' AND COLUMN_NAME = 'is_superadmin_utilisateur'
        )
        BEGIN
            ALTER TABLE utilisateurs ADD is_superadmin_utilisateur BIT NOT NULL DEFAULT 0
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'utilisateurs' AND COLUMN_NAME = 'securitystamp_utilisateur'
        )
        BEGIN
            ALTER TABLE utilisateurs ADD securitystamp_utilisateur NVARCHAR(64) NULL
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'utilisateurs' AND COLUMN_NAME = 'permissionsversion_utilisateur'
        )
        BEGIN
            ALTER TABLE utilisateurs ADD permissionsversion_utilisateur INT NOT NULL DEFAULT 1
        END
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE utilisateurs
        SET securitystamp_utilisateur = CONVERT(NVARCHAR(64), NEWID())
        WHERE securitystamp_utilisateur IS NULL OR LTRIM(RTRIM(securitystamp_utilisateur)) = ''
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE utilisateurs
        SET permissionsversion_utilisateur = 1
        WHERE permissionsversion_utilisateur IS NULL OR permissionsversion_utilisateur < 1
        """);

    // (Les liens de traçabilité bonlivraison→commandevente, bonreception→commandeachat et
    // factureclient→bonlivraison étaient recréés ici en ON DELETE SET NULL. Depuis les clés par
    // entreprise, ils sont (company_id, numéro) et créés par TenantKeyMigration plus bas, d'après
    // le modèle ; c'est le code des services qui vide le lien avant une suppression.)

    // Traçabilité "facture générée depuis un BL" (audit 2026-09-12, "Facture générée depuis un
    // Bon de Livraison... la suppression restitue du stock à tort" — voir TODO.md) : nouvelle
    // colonne nullable, jamais renseignée pour une facture normale, mise par
    // CreateFromBonLivraisonAsync — DeleteAsync s'en sert pour ne pas restituer un stock que
    // cette facture n'a jamais décrémenté elle-même. FK en SET NULL (même convention que
    // bonlivraison.numero_commandevente ci-dessus) : supprimer le BL source ne doit pas être
    // bloqué par une facture déjà émise à partir de lui.
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'factureclient' AND COLUMN_NAME = 'numero_bl_origine_factureclient'
        )
        BEGIN
            ALTER TABLE factureclient ADD numero_bl_origine_factureclient NVARCHAR(20) NULL
        END
        """);

    // Jeton de concurrence optimiste (audit 2026-09-12, "Absence de jeton de concurrence" — voir
    // TODO.md) sur les 7 entités documents. ROWVERSION est géré entièrement par SQL Server : auto-
    // rempli à l'ajout de la colonne pour les lignes existantes, ré-incrémenté automatiquement à
    // chaque UPDATE — aucun backfill manuel nécessaire, contrairement aux autres colonnes ajoutées
    // dans ce fichier. EF Core (via [Timestamp] sur RowVersion, voir les modèles) détecte seul
    // toute modification concurrente et SaveChangesGuardedAsync traduit déjà
    // DbUpdateConcurrencyException en message clair.
    foreach (var (table, column) in new[]
    {
        ("devisClient", "rowversion_devis"),
        ("commandevente", "rowversion_commandevente"),
        ("bonlivraison", "rowversion_bonlivraison"),
        ("factureclient", "rowversion_factureclient"),
        ("commandeachat", "rowversion_commandeachat"),
        ("bonreception", "rowversion_bonreception"),
        ("facturefournisseur", "rowversion_facturefournisseur"),
    })
    {
        db.Database.ExecuteSqlRaw($"""
            IF NOT EXISTS (
                SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = '{table}' AND COLUMN_NAME = '{column}'
            )
            BEGIN
                ALTER TABLE {table} ADD {column} ROWVERSION
            END
            """);
    }

    // ── RBAC seed ──────────────────────────────────────────────────────────
    // Default company (let IDENTITY assign the PK — don't specify id_company)
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT 1 FROM company WHERE slug_company = 'default')
            INSERT INTO company (name_company, slug_company, plan_company)
            VALUES ('Entreprise Défaut', 'default', 'Standard')
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE u
        SET u.company_id_utilisateur = c.id_company
        FROM utilisateurs u
        CROSS APPLY (
            SELECT TOP 1 id_company
            FROM company
            ORDER BY id_company
        ) c
        WHERE u.is_superadmin_utilisateur = 0
          AND u.company_id_utilisateur IS NULL
        """);

    // Fiche entreprise cloisonnée par Company : la ou les fiches existantes (avant cloisonnement,
    // une seule fiche partagée par tous) sont rattachées à la première entreprise, comme les
    // autres tables métier ci-dessous.
    db.Database.ExecuteSqlRaw("""
        IF COL_LENGTH('entreprise', 'company_id_entreprise') IS NULL
            ALTER TABLE entreprise ADD company_id_entreprise INT NULL REFERENCES company(id_company);
        """);

    // Logo téléversé depuis la fiche Entreprise, stocké en base (data URI) — voir LogoImage.
    db.Database.ExecuteSqlRaw("""
        IF COL_LENGTH('entreprise', 'logo_image_entreprise') IS NULL
            ALTER TABLE entreprise ADD logo_image_entreprise NVARCHAR(MAX) NULL;
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_entreprise = c.id_company
        FROM entreprise t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_entreprise IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_client = c.id_company
        FROM client t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_client IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_fournisseur = c.id_company
        FROM fournisseur t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_fournisseur IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_produit = c.id_company
        FROM produit t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_produit IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_devis = c.id_company
        FROM devisClient t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_devis IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_commandevente = c.id_company
        FROM commandevente t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_commandevente IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_bonlivraison = c.id_company
        FROM bonlivraison t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_bonlivraison IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_factureclient = c.id_company
        FROM factureclient t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_factureclient IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_commandeachat = c.id_company
        FROM commandeachat t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_commandeachat IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_bonreception = c.id_company
        FROM bonreception t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_bonreception IS NULL
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE t
        SET company_id_facturefournisseur = c.id_company
        FROM facturefournisseur t
        CROSS APPLY (SELECT TOP 1 id_company FROM company ORDER BY id_company) c
        WHERE t.company_id_facturefournisseur IS NULL
        """);

    // Clés par entreprise : (company_id, code) au lieu du code seul, global à la base — sans quoi
    // une deuxième entreprise ne peut créer ni client, ni produit, ni document (CL00001 déjà pris).
    // Doit venir après les rattachements ci-dessus (company_id devient obligatoire) et avant toute
    // requête EF sur ces tables. Ne fait rien sur une base déjà à ce schéma.
    Web_GestCom.Data.TenantKeyMigration.Apply(
        db, scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("TenantKeyMigration"));

    db.Database.ExecuteSqlRaw("""
        UPDATE utilisateurs
        SET is_superadmin_utilisateur = 1
        WHERE role_utilisateur = 'SuperAdmin'
        """);

    db.Database.ExecuteSqlRaw("""
        UPDATE utilisateurs
        SET role_utilisateur = 'SuperAdmin',
            company_id_utilisateur = NULL
        WHERE is_superadmin_utilisateur = 1
        """);

    // Permissions (document modules) — seeded as one batch with IDENTITY_INSERT
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT 1 FROM permission WHERE id_permission = 1)
        BEGIN
            SET IDENTITY_INSERT permission ON;
            INSERT INTO permission (id_permission, feature_permission, action_permission) VALUES  (1,'factures','view'),(2,'factures','create'),(3,'factures','update'),(4,'factures','delete'),
             (5,'devis','view'),(6,'devis','create'),(7,'devis','update'),(8,'devis','delete'),
             (9,'commandes-vente','view'),(10,'commandes-vente','create'),(11,'commandes-vente','update'),(12,'commandes-vente','delete'),
             (13,'bons-livraison','view'),(14,'bons-livraison','create'),(15,'bons-livraison','update'),(16,'bons-livraison','delete'),
             (17,'commandes-achat','view'),(18,'commandes-achat','create'),(19,'commandes-achat','update'),(20,'commandes-achat','delete'),
             (21,'bons-reception','view'),(22,'bons-reception','create'),(23,'bons-reception','update'),(24,'bons-reception','delete'),
             (25,'factures-fournisseur','view'),(26,'factures-fournisseur','create'),(27,'factures-fournisseur','update'),(28,'factures-fournisseur','delete');
            SET IDENTITY_INSERT permission OFF;
        END
        """);

    // Ensure master-data permissions exist (clients, fournisseurs, produits)
    db.Database.ExecuteSqlRaw("""
        INSERT INTO permission (feature_permission, action_permission)
        SELECT v.feature_permission, v.action_permission
        FROM (VALUES
            ('clients','view'),('clients','create'),('clients','update'),('clients','delete'),
            ('fournisseurs','view'),('fournisseurs','create'),('fournisseurs','update'),('fournisseurs','delete'),
            ('produits','view'),('produits','create'),('produits','update'),('produits','delete')
        ) AS v(feature_permission, action_permission)
        WHERE NOT EXISTS (
            SELECT 1
            FROM permission p
            WHERE p.feature_permission = v.feature_permission
              AND p.action_permission = v.action_permission
        )
        """);

    // Ensure global governance permissions exist (SuperAdmin only).
    db.Database.ExecuteSqlRaw("""
        INSERT INTO permission (feature_permission, action_permission)
        SELECT v.feature_permission, v.action_permission
        FROM (VALUES
            ('tenants','view'),('tenants','create'),('tenants','update'),('tenants','delete'),
            ('users-global','view'),('users-global','create'),('users-global','update'),('users-global','delete'),
            ('roles-global','view'),('roles-global','create'),('roles-global','update'),('roles-global','delete'),
            ('journal-global','view'),('journal-global','create'),('journal-global','update'),('journal-global','delete')
        ) AS v(feature_permission, action_permission)
        WHERE NOT EXISTS (
            SELECT 1
            FROM permission p
            WHERE p.feature_permission = v.feature_permission
              AND p.action_permission = v.action_permission
        )
        """);

    // System roles
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT 1 FROM app_role WHERE id_role = 1)
        BEGIN
            SET IDENTITY_INSERT app_role ON;
            INSERT INTO app_role (id_role, name_role, company_id_role) VALUES (1, 'Admin',   NULL);
            INSERT INTO app_role (id_role, name_role, company_id_role) VALUES (2, 'Manager', NULL);
            INSERT INTO app_role (id_role, name_role, company_id_role) VALUES (3, 'Employé', NULL);
            SET IDENTITY_INSERT app_role OFF;
        END
        """);

    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT 1 FROM app_role WHERE name_role = 'SuperAdmin' AND company_id_role IS NULL)
        BEGIN
            INSERT INTO app_role (name_role, company_id_role)
            VALUES ('SuperAdmin', NULL)
        END
        """);

    // RolePermissions: Admin=all document permissions, Manager=view+create+update, Employé=view+create
    for (int i = 1; i <= 28; i++)
        db.Database.ExecuteSqlRaw($"""
            IF NOT EXISTS (SELECT 1 FROM role_permission WHERE role_id=1 AND permission_id={i})
                INSERT INTO role_permission (role_id, permission_id) VALUES (1, {i})
            """);
    for (int m = 0; m < 7; m++)
        for (int a = 0; a < 3; a++)
        {
            int pid = m * 4 + a + 1;
            db.Database.ExecuteSqlRaw($"""
                IF NOT EXISTS (SELECT 1 FROM role_permission WHERE role_id=2 AND permission_id={pid})
                    INSERT INTO role_permission (role_id, permission_id) VALUES (2, {pid})
                """);
        }
    for (int m = 0; m < 7; m++)
        for (int a = 0; a < 2; a++) // view=0, create=1
        {
            int pid = m * 4 + a + 1;
            db.Database.ExecuteSqlRaw($"""
                IF NOT EXISTS (SELECT 1 FROM role_permission WHERE role_id=3 AND permission_id={pid})
                    INSERT INTO role_permission (role_id, permission_id) VALUES (3, {pid})
                """);
        }

    // Default grants for master-data modules (clients, fournisseurs, produits)
    db.Database.ExecuteSqlRaw("""
        INSERT INTO role_permission (role_id, permission_id)
        SELECT 1, p.id_permission
        FROM permission p
        WHERE p.feature_permission IN ('clients', 'fournisseurs', 'produits')
          AND NOT EXISTS (
              SELECT 1
              FROM role_permission rp
              WHERE rp.role_id = 1 AND rp.permission_id = p.id_permission
          )
        """);

    db.Database.ExecuteSqlRaw("""
        INSERT INTO role_permission (role_id, permission_id)
        SELECT 2, p.id_permission
        FROM permission p
        WHERE p.feature_permission IN ('clients', 'fournisseurs', 'produits')
          AND p.action_permission IN ('view', 'create', 'update')
          AND NOT EXISTS (
              SELECT 1
              FROM role_permission rp
              WHERE rp.role_id = 2 AND rp.permission_id = p.id_permission
          )
        """);

    db.Database.ExecuteSqlRaw("""
        INSERT INTO role_permission (role_id, permission_id)
        SELECT 3, p.id_permission
        FROM permission p
        WHERE p.feature_permission IN (
            'clients', 'factures', 'devis', 'commandes-vente', 'bons-livraison',
            'fournisseurs', 'commandes-achat', 'bons-reception', 'factures-fournisseur', 'produits'
        )
          AND p.action_permission IN ('view', 'create')
          AND NOT EXISTS (
              SELECT 1
              FROM role_permission rp
              WHERE rp.role_id = 3 AND rp.permission_id = p.id_permission
          )
        """);

    // Enforce employee policy: no update/delete and no global governance permissions.
    db.Database.ExecuteSqlRaw("""
        DELETE rp
        FROM role_permission rp
        INNER JOIN permission p ON p.id_permission = rp.permission_id
        WHERE rp.role_id = 3
          AND (
              p.action_permission IN ('update', 'delete')
              OR p.feature_permission IN ('tenants', 'users-global', 'roles-global', 'journal-global')
          )
        """);

    // SuperAdmin receives governance/global permissions only.
    db.Database.ExecuteSqlRaw("""
        INSERT INTO role_permission (role_id, permission_id)
        SELECT r.id_role, p.id_permission
        FROM app_role r
        CROSS JOIN permission p
        WHERE r.name_role = 'SuperAdmin'
          AND r.company_id_role IS NULL
          AND p.feature_permission IN ('tenants', 'users-global', 'roles-global', 'journal-global')
          AND NOT EXISTS (
              SELECT 1
              FROM role_permission rp
              WHERE rp.role_id = r.id_role AND rp.permission_id = p.id_permission
          )
        """);

    // Seed: créer admin par défaut si aucun utilisateur n'existe. Nécessite une entreprise —
    // EnsureTenantDefaults (UtilisateurService) exige désormais un CompanyId explicite ou un
    // tenant HTTP actif (aucun des deux n'existe pendant ce seed de démarrage), donc on seed
    // aussi une Company par défaut sur une base totalement vierge plutôt que de laisser
    // EnsureTenantDefaults deviner — un vrai bug de régression trouvé le 2026-09-18 : sur une
    // base neuve, ce bloc levait InvalidOperationException et faisait planter le démarrage.
    if (!db.Utilisateurs.Any())
    {
        var defaultCompany = db.Companies.FirstOrDefault();
        if (defaultCompany is null)
        {
            defaultCompany = new Company { Name = "Entreprise par défaut" };
            db.Companies.Add(defaultCompany);
            db.SaveChanges();
        }

        var utilisateurService = scope.ServiceProvider.GetRequiredService<IUtilisateurService>();
        utilisateurService.AddAsync(new Utilisateur
        {
            Login     = "admin",
            Prenom    = "Admin",
            Nom       = "Système",
            Role      = "Admin",
            Actif     = true,
            CompanyId = defaultCompany.Id
        }, "admin123").GetAwaiter().GetResult();
    }

    // Seed: créer un compte SuperAdmin dédié si aucun n'existe encore. Un rôle SuperAdmin distinct
    // (gestion globale de la plateforme uniquement, aucun accès aux données métier — voir
    // PermissionAuthorizationHandler/ServicePermissionGuard) doit avoir son propre compte plutôt
    // que de promouvoir le compte "admin" métier existant.
    if (!db.Utilisateurs.Any(u => u.IsSuperAdmin))
    {
        var utilisateurService = scope.ServiceProvider.GetRequiredService<IUtilisateurService>();
        utilisateurService.AddAsync(new Utilisateur
        {
            Login       = "superadmin",
            Prenom      = "Super",
            Nom         = "Admin",
            IsSuperAdmin = true,
            Actif       = true
        }, "SuperAdmin123!").GetAwaiter().GetResult();
    }

    // Sécurité (audit 2026-09-12, "Comptes par défaut à mot de passe connu" — voir TODO.md) :
    // avertir à chaque démarrage si admin/superadmin ont encore leur mot de passe d'origine.
    // Ne bloque jamais le démarrage — juste une trace explicite dans les logs, impossible à
    // manquer, tant que ce n'est pas changé en production.
    {
        var startupLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Program");
        var utilisateurService = scope.ServiceProvider.GetRequiredService<IUtilisateurService>();
        if (utilisateurService.AuthentifierAsync("admin", "admin123").GetAwaiter().GetResult() is not null)
            startupLogger.LogWarning(
                "SÉCURITÉ : le compte 'admin' utilise encore le mot de passe par défaut ('admin123'). " +
                "Changez-le avant toute mise en production.");
        if (utilisateurService.AuthentifierAsync("superadmin", "SuperAdmin123!").GetAwaiter().GetResult() is not null)
            startupLogger.LogWarning(
                "SÉCURITÉ : le compte 'superadmin' utilise encore le mot de passe par défaut ('SuperAdmin123!'). " +
                "Changez-le avant toute mise en production.");
    }

    var seedMockData = app.Configuration.GetValue<bool>("MockData:Enabled") ||
                       string.Equals(Environment.GetEnvironmentVariable("SEED_MOCK_DATA"), "true", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(Environment.GetEnvironmentVariable("SEED_MOCK_DATA"), "1", StringComparison.OrdinalIgnoreCase);

    if (seedMockData)
    {
        var mockLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("MockDataSeeder");
        MockDataSeeder.Seed(db, mockLogger);
    }

    // Backfill/sync legacy role_utilisateur values into user_role mapping table.
    var roleSyncService = scope.ServiceProvider.GetRequiredService<IUtilisateurService>();
    roleSyncService.SynchronizeLegacyRolesAsync().GetAwaiter().GetResult();
}

// Doit rester le premier middleware : tout ce qui suit lit le schéma et l'adresse du visiteur.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
// Entreprise suspendue (abonnement échu au-delà du délai de grâce) : tout est redirigé vers la
// page « Accès suspendu ». Après l'authentification, qui fournit l'entreprise de l'utilisateur.
app.UseMiddleware<Web_GestCom.Auth.SuspensionAccesMiddleware>();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorPages();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
