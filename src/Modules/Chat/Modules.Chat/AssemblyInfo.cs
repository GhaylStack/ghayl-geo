using System.Runtime.CompilerServices;
using GhaylGeo.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylGeo.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
