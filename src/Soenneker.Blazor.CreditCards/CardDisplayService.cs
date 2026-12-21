using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Soenneker.Blazor.CreditCards.Abstract;
using Soenneker.Blazor.CreditCards.Dtos;
using Soenneker.Extensions.String;

namespace Soenneker.Blazor.CreditCards;

/// <inheritdoc cref="ICardDisplayService"/>
public sealed partial class CardDisplayService : ICardDisplayService
{
    private static readonly Dictionary<string, CardStyle> _cardStyles = new()
    {
        {
            "visa", new CardStyle
            {
                Gradient ="linear-gradient(135deg, #2b6edc, #7ca8f8)", // deep royal blues
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "mastercard", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #000000, #434343)", // true black/charcoal
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "amex", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #016fd0, #70bdf0)", // vibrant Amex blue
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "discover", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #b7aead, #f1ece8)", // bright platinum white
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "jcb", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #002d62, #4ba3ff)", // electric navy
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "diners", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #444444, #cccccc)", // brushed steel
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
        {
            "unionpay", new CardStyle
            {
                Gradient = "linear-gradient(135deg, #005d8f, #7dd2fc)", // brighter contrast UnionPay blue
                Pattern = "none",
                LogoPosition = "right",
                LogoSize = "100px 60px"
            }
        },
    };


    public (string Type, string Issuer, string Program) DetectCardType(string cardNumber)
    {
        if (cardNumber.IsNullOrWhiteSpace())
            return ("unknown", "standard", "standard");

        if (cardNumber.Length > 64)
            return ("unknown", "standard", "standard");

        ReadOnlySpan<char> number = cardNumber;
        if (!number.ContainsAnyExceptInRange('0', '9'))
            return Classify(number, true);

        Span<char> digits = stackalloc char[64];
        int count = 0;
        bool ascii = true;
        foreach (char character in cardNumber)
        {
            if (!char.IsDigit(character))
                continue;

            digits[count++] = character;
            ascii &= char.IsAsciiDigit(character);
        }

        return Classify(digits[..count], ascii);
    }

    private static (string Type, string Issuer, string Program) Classify(ReadOnlySpan<char> number, bool ascii)
    {
        // Keep the original precedence for overlapping networks. Only JCB and Elo allow Unicode digit suffixes.
        int length = number.Length;
        if (length < 6)
            return ("unknown", "standard", "standard");

        char first = number[0];
        char second = number[1];
        ReadOnlySpan<char> prefix = number[..4];
        if (ascii)
        {
            if (first == '4' && length is 13 or 16)
                return ("visa", "visa", "standard");

            if ((length == 16 && (first == '5' && second is >= '1' and <= '5' || prefix is "2720")) ||
                (length == 15 && first == '2' && (second is >= '3' and <= '6' ||
                    second == '2' && number[2] >= '2' || second == '7' && number[2] <= '1')))
                return ("mastercard", "mastercard", "standard");

            if (length == 15 && first == '3' && second is '4' or '7')
                return ("amex", "amex", "standard");

            if (length == 16 && first == '6' && (prefix is "6011" || second == '5' || second == '4' && number[2] >= '4'))
                return ("discover", "discover", "standard");
        }

        if (length == 15 && prefix is "2131" or "1800" || length == 16 && number.StartsWith("35"))
            return ("jcb", "jcb", "standard");

        if (ascii)
        {
            if (length == 14 && first == '3' && (second is '6' or '8' || second == '0' && number[2] <= '5'))
                return ("diners", "diners", "standard");

            if (length is >= 16 and <= 19 && number.StartsWith("62"))
                return ("unionpay", "unionpay", "standard");

            if (length is >= 10 and <= 17 && first == '5' && second is '6' or '8' ||
                length is >= 12 and <= 19 && prefix is "5018" or "5020" or "5038" or "6304" or "6759" or "6761" or "6762" or "6763")
                return ("maestro", "maestro", "standard");
        }

        if (first is '4' or '5' or '6' && EloPattern().IsMatch(number))
            return ("elo", "elo", "standard");

        if (ascii && length == 16 && number.StartsWith("220") && number[3] <= '4')
            return ("mir", "mir", "standard");

        if (ascii && (length == 6 && prefix is "3841" && number[4] <= '2' || length == 16 && number.StartsWith("60")))
            return ("hipercard", "hipercard", "standard");

        return ("unknown", "standard", "standard");
    }

    public CardStyle GetCardStyle(string cardType, string issuer, string program)
    {
        if (_cardStyles.TryGetValue(cardType, out CardStyle? style))
            return CopyStyle(style, cardType);

        return new CardStyle
        {
            Type = cardType,
            Gradient = "linear-gradient(135deg, #666, #999)",
            Pattern = "none",
            LogoPosition = "right",
            LogoSize = "100px 60px"
        };
    }

    private static CardStyle CopyStyle(CardStyle style, string cardType)
    {
        return new CardStyle
        {
            Type = cardType,
            Gradient = style.Gradient,
            BackgroundColor = style.BackgroundColor,
            Pattern = style.Pattern,
            LogoPosition = style.LogoPosition,
            LogoSize = style.LogoSize,
            HasChip = style.HasChip,
            HasContactless = style.HasContactless,
            HasHologram = style.HasHologram
        };
    }

    [GeneratedRegex("^(4011(78|79)|4312(74|75)|4389(35|36)|4514(16|17)|4576(31|32)|4576(51|52)|5041(75|76)|5067(0[0-9]|1[0-9]|20)|5090(4[0-9]|5[0-9]|6[0-9]|7[0-9]|8[0-9])|6277(00|01|02)|6363(68|69)|6500(31|32|33)|6500(51|52)|6504(84|85)|6504(91|92)|6505(03|04)|6516(52|53)|6550(00|01))\\d*$")]
    private static partial Regex EloPattern();
}
