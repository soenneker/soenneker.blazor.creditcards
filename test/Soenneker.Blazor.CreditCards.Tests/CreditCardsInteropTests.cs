using AwesomeAssertions;
using Soenneker.Blazor.CreditCards.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Blazor.CreditCards.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class CreditCardsInteropTests : HostedUnitTest
{
    private readonly ICreditCardsInterop _blazorlibrary;
    private readonly ICardDisplayService _displayService;

    public CreditCardsInteropTests(Host host) : base(host)
    {
        _blazorlibrary = Resolve<ICreditCardsInterop>(true);
        _displayService = Resolve<ICardDisplayService>(true);
    }

    [Test]
    public void Network_detection_preserves_precedence_and_digit_rules()
    {
        _displayService.DetectCardType("4011 7800 0000 0000").Type.Should().Be("visa");
        _displayService.DetectCardType("401178").Type.Should().Be("elo");
        _displayService.DetectCardType("6011000000000000").Type.Should().Be("discover");
        _displayService.DetectCardType("2720000000000000").Type.Should().Be("mastercard");
        _displayService.DetectCardType("35" + new string('٢', 14)).Type.Should().Be("jcb");
        _displayService.DetectCardType("4" + new string('٢', 15)).Type.Should().Be("unknown");
    }

    [Test]
    public void Card_styles_are_independent()
    {
        var first = _displayService.GetCardStyle("visa", "visa", "standard");
        first.Gradient = "changed";

        var second = _displayService.GetCardStyle("visa", "visa", "standard");

        second.Gradient.Should().NotBe("changed");
    }

    [Test]
    public void Oversized_card_number_is_not_detected()
    {
        var result = _displayService.DetectCardType(new string('4', 65));

        result.Type.Should().Be("unknown");
    }
}
