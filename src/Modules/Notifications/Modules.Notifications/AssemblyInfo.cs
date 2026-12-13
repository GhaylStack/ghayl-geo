using System.Runtime.CompilerServices;
using GhaylGeo.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylGeo.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
