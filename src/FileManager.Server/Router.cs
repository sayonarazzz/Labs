namespace FileManager.Server;

public static class Router
{
    public static Routes Resolve(string method, string path) => (method, path) switch
    {
        ("GET", "/") => Routes.Home,
        ("GET", "/status") => Routes.Status, 
        _ => Routes.NotFound
    };
}

public enum Routes
{
    Home,
    Status,
    NotFound
}