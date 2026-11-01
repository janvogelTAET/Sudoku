using System.Text.Json;
using SudokuWeb.Services;

namespace SudokuWeb.Tests;

public class ShoppingListTests
{
    [Fact]
    public void Add_ParsesQuantityAndGuessesCategory()
    {
        var list = new ShoppingList();
        var result = list.Add("2 Milch");

        Assert.NotNull(result);
        Assert.False(result.AlreadyThere);
        Assert.Equal("Milch", result.Item.Name);
        Assert.Equal("2", result.Item.Quantity);
        Assert.Equal(ShopCategory.Milch, result.Item.Category);
        Assert.False(result.Item.Done);
    }

    [Fact]
    public void Add_EmptyText_AddsNothing()
    {
        var list = new ShoppingList();
        Assert.Null(list.Add("   "));
        Assert.Empty(list.Items);
    }

    [Fact]
    public void Add_SameOpenItemTwice_KeepsOneEntry()
    {
        var list = new ShoppingList();
        list.Add("Milch");
        var again = list.Add("milch");

        Assert.True(again!.AlreadyThere);
        Assert.Single(list.Items);
        Assert.Equal(0, list.State.History["milch"].Count);     // gezählt wird erst beim Abhaken
    }

    [Fact]
    public void Add_NewQuantityReplacesOldOne()
    {
        var list = new ShoppingList();
        list.Add("Milch");
        list.Add("3 Milch");
        Assert.Equal("3", Assert.Single(list.Items).Quantity);
    }

    [Fact]
    public void Add_CheckedItem_ComesBackAsOpen()
    {
        var list = new ShoppingList();
        var item = list.Add("Brot")!.Item;
        list.Toggle(item.Id);
        Assert.Equal(0, list.OpenCount);

        var again = list.Add("Brot")!;
        Assert.False(again.AlreadyThere);
        Assert.Same(item, again.Item);
        Assert.False(item.Done);
        Assert.Single(list.Items);
        Assert.Equal(1, list.State.History["brot"].Count);      // Wieder-Hinzufügen zählt nicht als Einkauf
    }

    [Fact]
    public void CheckingOff_CountsAsAPurchase_AndUncheckingTakesItBack()
    {
        var list = new ShoppingList();
        var item = list.Add("Brot")!.Item;

        list.Toggle(item.Id);                                   // gekauft
        Assert.Equal(1, list.State.History["brot"].Count);

        list.Toggle(item.Id);                                   // verklickt, Haken wieder weg
        Assert.Equal(0, list.State.History["brot"].Count);

        list.Toggle(item.Id);
        list.Toggle(item.Id);
        list.Toggle(item.Id);
        Assert.Equal(1, list.State.History["brot"].Count);
    }

    [Fact]
    public void Count_NeverGoesBelowZero()
    {
        var list = new ShoppingList();
        var item = list.Add("Brot")!.Item;
        list.State.History["brot"].Count = 0;
        item.Done = true;                                       // Altdaten: abgehakt, aber nie gezählt

        list.Toggle(item.Id);
        Assert.Equal(0, list.State.History["brot"].Count);
    }

    [Fact]
    public void OpenGroups_CanKeepJustCheckedItemsForTheAnimation()
    {
        var list = new ShoppingList();
        var milk = list.Add("Milch")!.Item;
        var bread = list.Add("Brot")!.Item;
        list.Toggle(milk.Id);
        list.Toggle(bread.Id);

        Assert.Empty(list.OpenGroups());
        var kept = list.OpenGroups(new HashSet<string> { milk.Id });
        Assert.Equal(["Milch"], kept.SelectMany(g => g.Items).Select(i => i.Name));
    }

    [Fact]
    public void Toggle_ChecksAndUnchecks()
    {
        var list = new ShoppingList();
        var item = list.Add("Brot")!.Item;

        list.Toggle(item.Id);
        Assert.True(item.Done);
        Assert.Equal(1, list.DoneCount);

        list.Toggle(item.Id);
        Assert.False(item.Done);
        Assert.Equal(1, list.OpenCount);
    }

    [Fact]
    public void OpenGroups_FollowSupermarketOrder_AndHideDoneAndEmpty()
    {
        var list = new ShoppingList();
        list.Add("Spülmittel");
        list.Add("Milch");
        list.Add("Äpfel");
        list.Add("Butter");
        list.Toggle(list.Items.First(i => i.Name == "Butter").Id);

        var groups = list.OpenGroups();

        Assert.Equal([ShopCategory.ObstGemuese, ShopCategory.Milch, ShopCategory.Haushalt], groups.Select(g => g.Category));
        Assert.Equal(["Milch"], groups[1].Items.Select(i => i.Name));
    }

    [Fact]
    public void Edit_ChangesTextQuantityAndNote()
    {
        var list = new ShoppingList();
        var item = list.Add("Milch")!.Item;

        list.Edit(item.Id, "Hafermilch", " 2 ", " ungesüßt ");

        Assert.Equal("Hafermilch", item.Name);
        Assert.Equal("2", item.Quantity);
        Assert.Equal("ungesüßt", item.Note);
    }

    [Fact]
    public void Edit_RenameRecomputesCategory()
    {
        var list = new ShoppingList();
        var item = list.Add("Xyzzy")!.Item;
        Assert.Equal(ShopCategory.Sonstiges, item.Category);

        list.Edit(item.Id, "Shampoo", "", "");
        Assert.Equal(ShopCategory.Drogerie, item.Category);
    }

    [Fact]
    public void Edit_EmptyNameKeepsTheOldOne()
    {
        var list = new ShoppingList();
        var item = list.Add("Milch")!.Item;
        list.Edit(item.Id, "  ", "3", "");
        Assert.Equal("Milch", item.Name);
        Assert.Equal("3", item.Quantity);
    }

    [Fact]
    public void SetCategory_IsRememberedForNextTime()
    {
        var list = new ShoppingList();
        var item = list.Add("Xyzzy")!.Item;
        list.SetCategory(item.Id, ShopCategory.Getraenke);
        Assert.Equal(ShopCategory.Getraenke, item.Category);

        list.Remove(item.Id);
        var next = list.Add("xyzzy")!.Item;       // andere Schreibweise, gleicher Name
        Assert.Equal(ShopCategory.Getraenke, next.Category);
    }

    [Fact]
    public void SetCategory_BeatsTheKeywordMap()
    {
        var list = new ShoppingList();
        var item = list.Add("Milch")!.Item;
        list.SetCategory(item.Id, ShopCategory.Haushalt);
        list.Remove(item.Id);

        Assert.Equal(ShopCategory.Haushalt, list.Add("Milch")!.Item.Category);
    }

    [Fact]
    public void Remove_AndRestore_PutsItemBackWhereItWas()
    {
        var list = new ShoppingList();
        list.Add("Milch");
        var middle = list.Add("Brot")!.Item;
        list.Add("Äpfel");

        var removed = list.Remove(middle.Id)!;
        Assert.Equal(["Milch", "Äpfel"], list.Items.Select(i => i.Name));

        list.Restore([removed]);
        Assert.Equal(["Milch", "Brot", "Äpfel"], list.Items.Select(i => i.Name));
    }

    [Fact]
    public void RemoveDone_AndRestore_BringsBackAllInOrder()
    {
        var list = new ShoppingList();
        foreach (string name in new[] { "Milch", "Brot", "Äpfel", "Butter" }) list.Add(name);
        list.Toggle(list.Items[0].Id);
        list.Toggle(list.Items[2].Id);

        var removed = list.RemoveDone();
        Assert.Equal(2, removed.Count);
        Assert.Equal(["Brot", "Butter"], list.Items.Select(i => i.Name));

        list.Restore(removed);
        Assert.Equal(["Milch", "Brot", "Äpfel", "Butter"], list.Items.Select(i => i.Name));
        Assert.Equal(2, list.DoneCount);
    }

    [Fact]
    public void Remove_UnknownId_DoesNothing()
    {
        var list = new ShoppingList();
        list.Add("Milch");
        Assert.Null(list.Remove("nope"));
        Assert.Single(list.Items);
    }

    [Fact]
    public void AddMany_CountsNewItems_AndMarksDoneOnes()
    {
        var list = new ShoppingList();
        list.Add("Milch");

        int added = list.AddMany(PasteParser.Parse("- Milch\n- Eier\n✓ Brot"));

        Assert.Equal(2, added);
        Assert.Equal(3, list.Items.Count);
        Assert.True(list.Items.Single(i => i.Name == "Brot").Done);
        Assert.Equal(1, list.State.History["brot"].Count);        // schon abgehakt eingefügt = gekauft
    }

    [Fact]
    public void History_DoesNotGrowWithoutLimit()
    {
        var list = new ShoppingList();
        for (int i = 0; i < 600; i++) list.Add($"Artikel{i}");
        Assert.True(list.State.History.Count <= 400);
        Assert.Contains("artikel599", list.State.History.Keys);     // das Neueste bleibt
    }

    [Fact]
    public void SavesAndLoadsAsJson_WithTheSourceGeneratedContext()
    {
        var list = new ShoppingList();
        var milk = list.Add("2 Milch")!.Item;
        list.Add("Xyzzy");
        list.SetCategory(list.Items[1].Id, ShopCategory.Drogerie);
        list.Edit(milk.Id, "Milch", "2", "laktosefrei");
        list.Toggle(milk.Id);

        string json = JsonSerializer.Serialize(list.State, AppJsonContext.Default.ShoppingState);
        Assert.Contains("\"Milch\"", json);                // Abteilungen stehen als Text drin, nicht als Zahl
        var loaded = new ShoppingList(JsonSerializer.Deserialize(json, AppJsonContext.Default.ShoppingState)!);

        Assert.Equal(2, loaded.Items.Count);
        Assert.True(loaded.Items[0].Done);
        Assert.Equal("laktosefrei", loaded.Items[0].Note);
        Assert.Equal(ShopCategory.Drogerie, loaded.Items[1].Category);
        Assert.Equal(ShopCategory.Drogerie, loaded.CategoryFor("xyzzy"));
        Assert.Equal(list.State.Counter, loaded.State.Counter);
    }

    [Fact]
    public void KeyOf_IgnoresCaseAndSpaces()
        => Assert.Equal("rote bete", ShoppingList.KeyOf("  Rote   BETE "));
}
