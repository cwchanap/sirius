using GdUnit4;
using static GdUnit4.Assertions;
namespace Hoshikawa.Tests;

// The save file is plain JSON of SaveData: what goes in comes back, and a file that does not parse is no save, not a crash on the title.
[TestSuite]
public class SaveTest
{
    static SaveData Journey()=>new(Quest.Beyond,4,new[]{"Gate","Rockfall"},new[]{"Main doors","Teahouse ladder"},new[]{"Drying yard"},new[]{"Lobby"},new[]{0,2},new[]{1},
        new(){["remedy"]=4,["pouch"]=1,["terminal"]=1},new(){["hp"]=2,["atk"]=1},135);
    [TestCase]
    public void ASaveReadsBackAsItWasWritten()
    {
        var save=Journey();var back=SaveData.FromJson(save.ToJson())!;
        AssertThat(back.ToJson()).IsEqual(save.ToJson());
        AssertThat(back.Quest).IsEqual(Quest.Beyond);AssertThat(back.RestedAt!.Value).IsEqual(4);AssertThat(back.Opened).ContainsExactly("Main doors","Teahouse ladder");
        AssertThat(back.Down).ContainsExactly(0,2);AssertThat(back.Items["remedy"]).IsEqual(4);AssertThat(back.Points["hp"]).IsEqual(2);AssertThat(back.Stardust).IsEqual(135);
    }
    // Before her first rest RestedAt is null, and stays null through the file, so a Continue brings her back in Hoshikawa's street.
    [TestCase]
    public void ANeverRestedJourneyStaysNeverRested()
    {
        var save=Journey() with {RestedAt=null};var back=SaveData.FromJson(save.ToJson())!;
        AssertThat(back.RestedAt.HasValue).IsFalse();AssertThat(back.ToJson()).IsEqual(save.ToJson());
    }
    [TestCase]
    public void ABrokenFileIsNoSave()
    {
        AssertThat(SaveData.FromJson("")).IsNull();
        AssertThat(SaveData.FromJson("{\"Quest\":")).IsNull();
        // Valid JSON that leaves the lists out, or names a Starwell the table does not have, is no save either.
        AssertThat(SaveData.FromJson("{}")).IsNull();AssertThat(SaveData.FromJson("{\"Quest\":0,\"RestedAt\":null}")).IsNull();
        AssertThat(SaveData.FromJson((Journey() with {RestedAt=World.SavePoints.Length}).ToJson())).IsNull();AssertThat(SaveData.FromJson((Journey() with {RestedAt=-1}).ToJson())).IsNull();
        AssertThat(SaveData.FromJson(Journey().ToJson()[..40])).IsNull();
    }
    // A dev run or capture must never overwrite the journey on disk, so only the plain launch, with at most a language flag, keeps it.
    [TestCase]
    public void OnlyAPlainLaunchKeepsTheJourney()
    {
        var none=System.Array.Empty<string>();
        AssertThat(SaveData.Plain(none,none)).IsTrue();AssertThat(SaveData.Plain(new[]{"--path","."},new[]{"--lang=ja"})).IsTrue();
        foreach(var user in new[]{"--play","--capture=res://artifacts/village.png","--self-test","--gdunit-e2e","--station"})AssertThat(SaveData.Plain(none,new[]{user})).IsFalse();
        AssertThat(SaveData.Plain(new[]{"--script","res://tools/review_dialogue.gd"},none)).IsFalse();
    }
    // A load lays its counts and points back over what a fresh prologue starts with, rather than adding to them.
    [TestCase]
    public void ItemsAndGrowthAreSetBackWhole()
    {
        var bag=new Inventory();bag.Set(Journey().Items);
        AssertThat(bag.Count("remedy")).IsEqual(4);AssertThat(bag.Count("pouch")).IsEqual(1);AssertThat(bag.Capacity("remedy")).IsEqual(4);
        AssertThat(bag.Held.Select(i=>i.Id)).ContainsExactly("remedy","pouch","terminal");
        var growth=new Growth();growth.Stardust=999;growth.Set(Journey().Points,135);
        AssertThat(growth.Level).IsEqual(4);AssertThat(growth.Points("hp")).IsEqual(2);AssertThat(growth.Stardust).IsEqual(135);
        AssertThat(new Dictionary<string,int>(growth.Raised)).IsEqual(Journey().Points);
    }
}
