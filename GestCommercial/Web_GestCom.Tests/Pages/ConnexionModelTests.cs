using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Web_GestCom.Pages.Compte;
using Web_GestCom.Services;
using Web_GestCom.Tests.Auth;
using Xunit;

namespace Web_GestCom.Tests.Pages;

public class ConnexionModelTests
{
    // La protection anti-bruteforce compte par adresse : si la page retenait le premier saut de
    // X-Forwarded-For, il suffirait d'en inventer un à chaque essai pour ne jamais être bloqué.
    [Fact]
    public async Task OnPostAsync_WhenForwardedForFirstHopIsSpoofed_ShouldEvaluateTheAddressAddedByTheProxy()
    {
        // Arrange — réponse « bloqué » pour s'arrêter avant l'authentification.
        var protection = new Mock<ILoginProtectionService>();
        protection.Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTimeOffset>()))
            .Returns(new LoginProtectionDecision(true, null, "ip-locked", []));

        var model = new ConnexionModel(
            Mock.Of<IUtilisateurService>(),
            protection.Object,
            Mock.Of<IJournalActiviteService>(),
            new ConfigurationBuilder().Build(),
            NullLogger<ConnexionModel>.Instance)
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() },
            Input = new ConnexionModel.InputModel { Login = "admin", Password = "x" }
        };
        await ProxyDeConfianceTests.AppliquerAsync(model.HttpContext, "172.18.0.3", "198.51.100.200, 203.0.113.7");

        // Act
        await model.OnPostAsync();

        // Assert
        protection.Verify(p => p.Evaluate("admin", "203.0.113.7", It.IsAny<DateTimeOffset>()), Times.Once);
    }
}
