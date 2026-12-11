using Tetris.Core;
using Desktop;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TetrisCourse");
builder.Services.AddSingleton(new GameRecords(path));
builder.Services.AddSingleton(new ScoreHistory(Path.Combine(path, "scores.db")));
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
