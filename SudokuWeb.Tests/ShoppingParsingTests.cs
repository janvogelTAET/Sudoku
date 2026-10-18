namespace SudokuWeb.Tests;

public class QuantityParserTests
{
    [Theory]
    [InlineData("2 Milch", "Milch", "2")]
    [InlineData("500g Mehl", "Mehl", "500 g")]
    [InlineData("500 g Mehl", "Mehl", "500 g")]
    [InlineData("1,5 l Milch", "Milch", "1,5 l")]
    [InlineData("2 Liter Wasser", "Wasser", "2 l")]
    [InlineData("3 Stück Brötchen", "Brötchen", "3 Stk.")]
    [InlineData("2 Packungen Nudeln", "Nudeln", "2 Packungen")]
    [InlineData("2x Äpfel", "Äpfel", "2")]
    [InlineData("2 x Äpfel", "Äpfel", "2")]
    [InlineData("Eier x6", "Eier", "6")]
    [InlineData("Eier ×6", "Eier", "6")]
    [InlineData("Eier 6x", "Eier", "6")]
    [InlineData("Mehl 500g", "Mehl", "500 g")]
    [InlineData("Milch 1 l", "Milch", "1 l")]
    [InlineData("1/2 Brot", "Brot", "1/2")]
    public void ParsesQuantity(string input, string name, string quantity)
    {
        var parsed = QuantityParser.Parse(input);
        Assert.Equal(name, parsed.Name);
        Assert.Equal(quantity, parsed.Quantity);
    }

    [Theory]
    [InlineData("Milch", "Milch")]
    [InlineData("  milch  ", "Milch")]
    [InlineData("Vitamin B12", "Vitamin B12")]       // Zahl am Ende ohne x/Einheit ist keine Menge
    [InlineData("Pizza 4 Käse", "Pizza 4 Käse")]
    [InlineData("2 Kopfsalat", "Kopfsalat")]          // "kopf" ist nur dann eine Einheit, wenn es allein steht
    [InlineData("500g", "500g")]                      // nur eine Menge, kein Name -> alles bleibt Name
    [InlineData("7up", "7up")]
    public void NoQuantity_KeepsName(string input, string name)
    {
        var parsed = QuantityParser.Parse(input);
        Assert.Equal(name, parsed.Name);
        if (input != "2 Kopfsalat") Assert.Equal("", parsed.Quantity);
    }

    [Fact]
    public void KopfsalatIsACount()
        => Assert.Equal(new ParsedItem("Kopfsalat", "2"), QuantityParser.Parse("2 Kopfsalat"));

    [Fact]
    public void EmptyInput_IsEmpty()
    {
        Assert.Equal("", QuantityParser.Parse(null).Name);
        Assert.Equal("", QuantityParser.Parse("   ").Name);
    }

    [Fact]
    public void CollapsesWhitespace()
        => Assert.Equal(new ParsedItem("Rote bete", "2"), QuantityParser.Parse("  2    rote   bete "));
}

public class CategorizerTests
{
    [Theory]
    [InlineData("Äpfel", ShopCategory.ObstGemuese)]
    [InlineData("Bananen", ShopCategory.ObstGemuese)]
    [InlineData("Kartoffeln", ShopCategory.ObstGemuese)]
    [InlineData("Preiselbeeren", ShopCategory.ObstGemuese)]   // enthält "reis", ist aber Obst
    [InlineData("Weintrauben", ShopCategory.ObstGemuese)]     // enthält "wein", ist aber Obst
    [InlineData("Wassermelone", ShopCategory.ObstGemuese)]    // enthält "wasser"
    [InlineData("Brötchen", ShopCategory.Brot)]
    [InlineData("Vollkornbrot", ShopCategory.Brot)]
    [InlineData("Knoblauchbrot", ShopCategory.Brot)]
    [InlineData("Hähnchenbrustfilet", ShopCategory.Fleisch)]
    [InlineData("Lachs", ShopCategory.Fleisch)]
    [InlineData("Salami", ShopCategory.Fleisch)]
    [InlineData("Milch", ShopCategory.Milch)]
    [InlineData("Hafermilch", ShopCategory.Milch)]
    [InlineData("Eier", ShopCategory.Milch)]
    [InlineData("Ei", ShopCategory.Milch)]
    [InlineData("Joghurt", ShopCategory.Milch)]
    [InlineData("Naturjoghurt", ShopCategory.Milch)]
    [InlineData("Butter", ShopCategory.Milch)]
    [InlineData("Mozzarella", ShopCategory.Milch)]
    [InlineData("Tiefkühlpizza", ShopCategory.Tiefkuehl)]
    [InlineData("TK-Spinat", ShopCategory.Tiefkuehl)]
    [InlineData("Eis", ShopCategory.Tiefkuehl)]
    [InlineData("Pommes", ShopCategory.Tiefkuehl)]
    [InlineData("Nudeln", ShopCategory.Vorrat)]
    [InlineData("Basmatireis", ShopCategory.Vorrat)]
    [InlineData("Reis", ShopCategory.Vorrat)]
    [InlineData("Mehl", ShopCategory.Vorrat)]
    [InlineData("Vollmilchschokolade", ShopCategory.Vorrat)]  // enthält "milch", ist aber Schokolade
    [InlineData("Kokosmilch", ShopCategory.Vorrat)]
    [InlineData("Erdnussbutter", ShopCategory.Vorrat)]
    [InlineData("Butterkekse", ShopCategory.Vorrat)]
    [InlineData("Tomatenmark", ShopCategory.Vorrat)]
    [InlineData("Gehackte Tomaten", ShopCategory.Vorrat)]
    [InlineData("Olivenöl", ShopCategory.Vorrat)]
    [InlineData("Wasser", ShopCategory.Getraenke)]
    [InlineData("Apfelsaft", ShopCategory.Getraenke)]
    [InlineData("Apfelschorle", ShopCategory.Getraenke)]
    [InlineData("Kräutertee", ShopCategory.Getraenke)]
    [InlineData("Kaffee", ShopCategory.Getraenke)]
    [InlineData("Bier", ShopCategory.Getraenke)]
    [InlineData("Zahnpasta", ShopCategory.Drogerie)]
    [InlineData("Shampoo", ShopCategory.Drogerie)]
    [InlineData("Duschgel", ShopCategory.Drogerie)]
    [InlineData("Toilettenpapier", ShopCategory.Haushalt)]
    [InlineData("Spülmittel", ShopCategory.Haushalt)]
    [InlineData("Müllbeutel", ShopCategory.Haushalt)]
    [InlineData("Zitronenreiniger", ShopCategory.Haushalt)]
    [InlineData("Glühbirne", ShopCategory.Haushalt)]
    public void KnownWords(string name, ShopCategory expected)
        => Assert.Equal(expected, Categorizer.Guess(name));

    [Theory]
    [InlineData("")]
    [InlineData("Xyzzy")]
    [InlineData("Geschenk für Oma")]
    public void UnknownWords_AreSonstiges(string name)
        => Assert.Equal(ShopCategory.Sonstiges, Categorizer.Guess(name));

    [Fact]
    public void IgnoresCase()
        => Assert.Equal(Categorizer.Guess("Milch"), Categorizer.Guess("MILCH"));

    [Fact]
    public void CategoryOrderFollowsTheSupermarketWalk()
    {
        Assert.Equal(ShopCategory.ObstGemuese, ShopCategoryText.All[0]);
        Assert.Equal(ShopCategory.Sonstiges, ShopCategoryText.All[^1]);
        Assert.True(ShopCategory.Tiefkuehl < ShopCategory.Vorrat);
    }

    [Fact]
    public void EveryCategoryHasLabelAndEmoji()
    {
        foreach (var c in ShopCategoryText.All)
        {
            Assert.NotEmpty(c.Label());
            Assert.NotEmpty(c.Emoji());
        }
    }
}

public class PasteParserTests
{
    private static string[] Names(string text) => PasteParser.Parse(text).Select(e => e.Text).ToArray();

    [Fact]
    public void OneItemPerLine_SkippingEmptyLines()
        => Assert.Equal(["Milch", "Eier", "Brot"], Names("Milch\n\nEier\r\nBrot\n"));

    [Theory]
    [InlineData("- Milch")]
    [InlineData("* Milch")]
    [InlineData("• Milch")]
    [InlineData("– Milch")]
    [InlineData("☐ Milch")]
    [InlineData("☐Milch")]
    [InlineData("[ ] Milch")]
    [InlineData("[] Milch")]
    [InlineData("- [ ] Milch")]
    [InlineData("1. Milch")]
    [InlineData("2) Milch")]
    public void StripsBulletsAndCheckboxes(string line)
    {
        var entry = Assert.Single(PasteParser.Parse(line));
        Assert.Equal("Milch", entry.Text);
        Assert.False(entry.Done);
    }

    [Theory]
    [InlineData("✓ Milch")]
    [InlineData("☑ Milch")]
    [InlineData("[x] Milch")]
    [InlineData("[X] Milch")]
    public void CheckedMarks_ComeInAsDone(string line)
    {
        var entry = Assert.Single(PasteParser.Parse(line));
        Assert.Equal("Milch", entry.Text);
        Assert.True(entry.Done);
    }

    [Fact]
    public void KeepsQuantitiesIntact()
        => Assert.Equal(["2 Milch", "1,5 kg Mehl", "Eier x6"], Names("- 2 Milch\n• 1,5 kg Mehl\n☐ Eier x6"));

    [Fact]
    public void SplitsCommaSeparatedLine_ButNotDecimalComma()
        => Assert.Equal(["Milch", "Eier", "Brot", "1,5 l Wasser"], Names("Milch, Eier; Brot, 1,5 l Wasser"));

    [Fact]
    public void RemovesWhatsAppPrefix()
    {
        Assert.Equal(["Milch"], Names("[18.10.26, 12:30:15] Jan: Milch"));
        Assert.Equal(["Milch"], Names("18.10.2026, 12:30 - Jan: Milch"));
    }

    [Fact]
    public void SkipsHeadersOfTheShareText()
    {
        string shared = "🛒 Einkaufsliste\n\n🥬 Obst & Gemüse\n☐ 2 Äpfel\n\n🧀 Milchprodukte\n✓ Butter";
        var entries = PasteParser.Parse(shared);
        Assert.Equal(["2 Äpfel", "Butter"], entries.Select(e => e.Text));
        Assert.Equal([false, true], entries.Select(e => e.Done));
    }

    [Fact]
    public void DropsDuplicatesAndGarbage()
        => Assert.Equal(["Milch"], Names("Milch\nmilch\n---\n...\n☐"));

    [Fact]
    public void LimitsLength()
        => Assert.Equal(80, Assert.Single(PasteParser.Parse(new string('a', 300))).Text.Length);

    [Fact]
    public void EmptyInput_GivesNothing()
    {
        Assert.Empty(PasteParser.Parse(null));
        Assert.Empty(PasteParser.Parse("  \n \n"));
    }
}

public class ShareFormatterTests
{
    private static ShoppingItem Item(string name, ShopCategory category, string quantity = "", bool done = false, string note = "")
        => new() { Name = name, Category = category, Quantity = quantity, Done = done, Note = note };

    [Fact]
    public void GroupsBySupermarketOrder_WithMarks()
    {
        var text = ShareFormatter.Format([
            Item("Milch", ShopCategory.Milch, "2"),
            Item("Äpfel", ShopCategory.ObstGemuese, "6"),
            Item("Butter", ShopCategory.Milch, done: true),
            Item("Käse", ShopCategory.Milch, note: "gerieben"),
        ]);

        Assert.Equal(
            "🛒 Einkaufsliste\n\n" +
            "🥬 Obst & Gemüse\n☐ 6 Äpfel\n\n" +
            "🧀 Milchprodukte\n☐ 2 Milch\n☐ Käse (gerieben)\n✓ Butter",
            text);
    }

    [Fact]
    public void CanLeaveOutDoneItems()
    {
        var text = ShareFormatter.Format([Item("Milch", ShopCategory.Milch), Item("Brot", ShopCategory.Brot, done: true)], includeDone: false);
        Assert.DoesNotContain("Brot", text);
        Assert.Contains("☐ Milch", text);
    }

    [Fact]
    public void SharedTextCanBePastedBack()
    {
        var original = new[]
        {
            Item("Milch", ShopCategory.Milch, "2"),
            Item("Mehl", ShopCategory.Vorrat, "500 g"),
            Item("Eier", ShopCategory.Milch, "6", done: true),
        };

        var list = new ShoppingList();
        list.AddMany(PasteParser.Parse(ShareFormatter.Format(original)));

        Assert.Equal(["2|Milch", "6|Eier", "500 g|Mehl"], list.Items.Select(i => $"{i.Quantity}|{i.Name}"));
        Assert.Equal([false, true, false], list.Items.Select(i => i.Done));
    }
}
