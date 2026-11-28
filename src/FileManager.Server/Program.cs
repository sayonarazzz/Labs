using FileManager.Server;
using System.Net;

class  Program
{
    static async Task Main(string[] args)
    {
        HttpServer server = new HttpServer(IPAddress.Loopback, 8080);

        await server.RunAsync();
    }
}