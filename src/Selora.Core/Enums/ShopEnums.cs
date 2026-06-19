namespace Selora.Core.Enums;

public enum ShopStatus
{
    Draft = 0,
    PreviewReady = 1,
    Live = 2,
    Failed = 3,
    Archived = 4
}

public enum DeploymentStatus
{
    PreviewGenerating = 0,
    PreviewReady = 1,
    Approved = 2,
    Deploying = 3,
    Live = 4,
    Failed = 5,
    RolledBack = 6
}

public enum MediaUsageType
{
    General = 0,
    Logo = 1,
    Banner = 2,
    Product = 3,
    Gallery = 4
}

public enum PageType
{
    Home = 0,
    About = 1,
    Products = 2,
    Gallery = 3,
    Contact = 4
}
