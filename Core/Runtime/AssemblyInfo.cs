using System.Runtime.CompilerServices;

// The platform assemblies implement the internal platform SPI (cover).
[assembly: InternalsVisibleTo("RiseOn.Ads.Platforms.Android")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Platforms.IOS")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Platforms.Editor")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Editor")]
[assembly: InternalsVisibleTo("RiseOn.Ads.AdMob")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Max")]
[assembly: InternalsVisibleTo("RiseOn.Ads.LevelPlay")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Tests.EditMode")]
[assembly: InternalsVisibleTo("RiseOn.Ads.Tests.PlayMode")]