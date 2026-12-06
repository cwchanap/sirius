using System.Text.Json;
using Godot;
namespace Hoshikawa;

// What a Continue brings back: the quest stage and the scenes heard, what Mio has opened, the yards she has cleared and the places she has
// reached inside the station, the Starwell she last rested at, the patrols she has shut down and the pickups she has taken (by their places
// in Game.Enemies and World.Pickups, which are built in a fixed order), what she carries, the points she has put in each stat and her
// stardust. Where she stood is not kept: she continues at that Starwell, as a defeat brings her back, rested and with the scouts and drones up.
public record SaveData(int Quest,int? RestedAt,string[] Heard,string[] Opened,string[] Cleared,string[] Reached,int[] Down,int[] Taken,
    Dictionary<string,int> Items,Dictionary<string,int> Points,int Stardust)
{
    public string ToJson()=>JsonSerializer.Serialize(this);
    // A file that does not parse, or parses without every list or with a Starwell the table lacks, is no save at all, so the title offers only
    // a new journey (System.Text.Json fills a field the file leaves out with null, whatever its type says).
    public static SaveData? FromJson(string json){try{return JsonSerializer.Deserialize<SaveData>(json) is {Whole:true} save?save:null;}catch(JsonException){return null;}}
    bool Whole=>Heard!=null&&Opened!=null&&Cleared!=null&&Reached!=null&&Down!=null&&Taken!=null&&Items!=null&&Points!=null&&(RestedAt is not {} at||at>=0&&at<World.SavePoints.Length);
    // Only a plain launch, onto the title with at most a language flag, plays the player's journey.
    public static bool Plain(string[] engine,string[] user)=>!engine.Contains("--script")&&user.All(a=>a.StartsWith("--lang="));
}
// One save, written at every Starwell rest and on leaving its screen, as every scene ends in play and on quitting from play; a quit
// mid-scene keeps the last one, so the scene is heard again. Any launch but a plain one (the self-test, godot-e2e, --play, a capture or
// viewpoint, a review --script) keeps its own file, emptied as it starts, and never touches the player's.
public partial class Game
{
    public string SavePath="user://save.json";
    private string SaveFile=>ProjectSettings.GlobalizePath(SavePath);
    public bool HasSave=>ReadSave()!=null;
    private void OpenSave(string[] args)
    {
        // A test that quits and launches again names its own file, kept across its launches: an engine flag, since godot-e2e passes the game
        // nothing after its --.
        if(OS.GetCmdlineArgs().FirstOrDefault(a=>a.StartsWith("--save-file=")) is {} named){SavePath=named["--save-file=".Length..];return;}
        if(SaveData.Plain(OS.GetCmdlineArgs(),args))return;
        SavePath="user://test-save.json";if(File.Exists(SaveFile))File.Delete(SaveFile);
    }
    public SaveData Snapshot()=>new(QuestStage,RestedAt,Heard.Order().ToArray(),Opened.Order().ToArray(),Cleared.Order().ToArray(),Reached.Order().ToArray(),
        Enemies.Select((e,i)=>(e,i)).Where(x=>x.e.Dead&&!x.e.Gone&&x.e.Kind==Enemy.Patrol).Select(x=>x.i).ToArray(),
        World.Pickups.Select((p,i)=>(p,i)).Where(x=>!x.p.Node.Visible).Select(x=>x.i).ToArray(),
        new(Player.Inventory.Counts),new(Player.Growth.Raised),Player.Growth.Stardust);
    public SaveData? ReadSave()=>File.Exists(SaveFile)?SaveData.FromJson(File.ReadAllText(SaveFile)):null;
    // Written whole beside the save and moved over it, so a crash mid-write leaves the last save as it was.
    public void SaveGame(){var temp=SaveFile+".tmp";File.WriteAllText(temp,Snapshot().ToJson());File.Move(temp,SaveFile,true);}
    // Play, a defeat and the screens over play can be saved; the title, a scene and its history cannot.
    private bool Saveable=>Mode is not (GameMode.Title or GameMode.Dialogue or GameMode.History)&&!(Mode==GameMode.Settings&&SettingsFrom==GameMode.Title);
    public void Quit(){if(Saveable)SaveGame();GetTree().Quit();}
    public override void _Notification(int what){if(what==NotificationWMCloseRequest&&Saveable)SaveGame();}
    // The title's Continue, onto the fresh prologue the game starts with (or a restart leaves): the story and what she has done laid back
    // down, then back at her Starwell as a defeat would bring her, the residents where the story has them.
    public void Continue()
    {
        if(ReadSave() is not {} save){Begin();return;}
        QuestStage=save.Quest;RestedAt=save.RestedAt;
        foreach(var (set,names) in new[]{(Heard,save.Heard),(Opened,save.Opened),(Cleared,save.Cleared),(Reached,save.Reached)}){set.Clear();set.UnionWith(names);}
        foreach(var part in World.Parts.Where(p=>p.Shortcut&&Opened.Contains(p.Name)))part.Swing(part.Open);
        World.ClearRockfall(QuestStage>=Quest.Beyond);
        foreach(int i in save.Down.Where(i=>i<Enemies.Count))Enemies[i].Lay();
        if(LeverPulled)foreach(var e in Enemies.Where(e=>!e.Gone&&OnPlatform2(e.Home)))e.Leave();
        foreach(int i in save.Taken.Where(i=>i<World.Pickups.Count))World.Pickups[i].Node.Visible=false;
        Player.Inventory.Set(save.Items);Player.Growth.Set(save.Points,save.Stardust);
        Retry();PlaceCast();Blackout=1;
    }
}
