using System.Text.Json;
using GdUnit4;
using GodotE2E;
using static GdUnit4.Assertions;
using static Hoshikawa.E2E.Hoshikawa;
namespace Hoshikawa.E2E;

// HPA-1303: the journey outlives the game. One launch takes Renji's mission, rests at Hoshikawa's Starwell and quits from the pause menu;
// a fresh launch on the same file offers CONTINUE and brings both back. The file is the test's own, never the player's save.
[TestSuite]
public class JourneySaveTest
{
    const int Rest=7,Mission=1,Well=0;
    [TestCase]
    public async Task AJourneySurvivesQuittingAndLaunchingAgain()
    {
        var dir=Path.Combine(Path.GetTempPath(),"hoshikawa-save-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);var save=Path.Combine(dir,"save.json");
        try
        {
            await E2EGame.RunAsync(Options(save),async (game,_)=>
            {
                AssertThat(await Labelled(game,"CONTINUE     →")).IsEmpty();
                await StartPlaying(game);
                var renji=await Position(game,await Find(game,"Renji"));await Place(game,Mio,renji.X,renji.Y+.3,renji.Z+2);await Frames(game,10);
                await PressE(game);await game.WaitForPropertyAsync(Root,"Mode",Dialogue);await PressEscape(game);await game.WaitForPropertyAsync(Root,"Mode",Playing);
                var well=await Position(game,"/root/Hoshikawa/Save point light Hoshikawa");await Place(game,Mio,well.X,well.Y,well.Z+2);await Frames(game,30);
                await PressE(game);await game.WaitForPropertyAsync(Root,"Mode",Rest);await PressEscape(game);await game.WaitForPropertyAsync(Root,"Mode",Playing);
                await PressEscape(game);await game.WaitForPropertyAsync(Root,"Mode",Paused);
                // Quit game saves and ends the process, which closes the harness's connection before the click's own reply can come back.
                try{await game.ClickNodeAsync((await Labelled(game,"Quit game")).Single());}catch(E2EException){}
            });
            var written=JsonDocument.Parse(File.ReadAllText(save)).RootElement;
            AssertThat(written.GetProperty("Quest").GetInt32()).IsEqual(Mission);AssertThat(written.GetProperty("RestedAt").GetInt32()).IsEqual(Well);
            await E2EGame.RunAsync(Options(save),async (game,_)=>
            {
                AssertThat(await Mode(game)).IsEqual(Title);AssertThat(await Labelled(game,"CONTINUE     →")).HasSize(1);
                await PressEnter(game);await game.WaitForPropertyAsync(Root,"Mode",Playing);
                AssertThat(await Get<int>(game,Root,"QuestStage")).IsEqual(Mission);
                AssertThat(await game.CallMethodAsync<string>(Root,"get","Objective")).StartsWith("Clear the old relay road");
                // RestedAt, an int?, is no Godot property; she is back beside the Starwell she rested at rather than in the street.
                var well=await Position(game,"/root/Hoshikawa/Save point light Hoshikawa");var mio=await Position(game,Mio);
                AssertThat(Math.Sqrt(Math.Pow(mio.X-well.X,2)+Math.Pow(mio.Z-well.Z,2))).IsLess(3.0);
            });
        }
        finally{Directory.Delete(dir,true);}
    }
}
