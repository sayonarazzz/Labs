using System.Net.Sockets;
using System.Net;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace FileManager.Server;

public sealed class HttpServer
{
    private readonly ProjectState state = new ProjectState();
    private string statusTemplate = string.Empty;
    private int Port { get; }
    private IPAddress Address { get; }
    
    public HttpServer(IPAddress address, int port)
    {
        Address = address;
        Port = port;
    }

    public async Task RunAsync()
    {
        TcpListener listener = new TcpListener(Address, Port);
        using CancellationTokenSource cts = CreateCancellationTokenSource(out ConsoleCancelEventHandler handler);

        try
        {
            string statusPath = Path.Combine(AppContext.BaseDirectory, "View", "status.html");
            statusTemplate = await File.ReadAllTextAsync(statusPath, cts.Token);
            
            listener.Start();
            Console.WriteLine($"Сервер запущен на {Port}");
            
            while (true)
            {
                using TcpClient client = await listener.AcceptTcpClientAsync(cts.Token);

                try
                {
                    Console.WriteLine($"{client.Client.RemoteEndPoint}");
                    await HandleClientAsync(client, cts.Token);
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"Ошибка обработки запроса: {ex.Message}");
                }
                catch (SocketException ex)
                {
                    Console.WriteLine($"Ошибка соединения: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
        {
            Console.WriteLine("Сервер принудительно остановили");
        }
        catch (SocketException)
        {
            Console.WriteLine("Чет пошло не то брат");
        }
        finally
        {
            Console.CancelKeyPress -= handler;
            listener.Stop();
            Console.WriteLine("Сервер остановлен");
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using NetworkStream stream = client.GetStream();
        string? header = await ReadHeaderAsync(stream, ct);

        if (header == null)
            return;
        
        int firstLine = header.IndexOf("\r\n",  StringComparison.Ordinal);
        string requestLine = header[..firstLine];
        Console.WriteLine(requestLine);
        
        string[] parts = requestLine.Split(' ');

        if (parts.Length != 3 || parts[0].Length == 0 || !parts[1].StartsWith('/') || parts[2] != "HTTP/1.1")
        {
            await WriteResponseAsync(stream, "400 Bad Request", "text/plain; charset=utf-8", "Некорректная строка запроса."u8.ToArray(), ct);
            return;
        }
        
        string method = parts[0];
        string path = parts[1].Split('?', 2)[0];

        state.RecordRequest();

        switch (Router.Resolve(method, path))
        {
            case Routes.Home:
                await SendRequest("index.html", stream, ct);
                break;

            case Routes.Status:
                await SendRequest("status.html", stream, ct);
                break;

            case Routes.NotFound:
            default:
                await WriteResponseAsync(stream, "404 Not Found", "text/plain; charset=utf-8", "Маршрут не найден."u8.ToArray(), ct);
                break;
        }
    }

    private async Task SendRequest(string nameFile, NetworkStream stream, CancellationToken ct)
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "View", $"{nameFile}");         // подумать над безопасностью
        byte[] body;

        try
        {
            if (nameFile == "status.html")
            {
                string html = statusTemplate.Replace("{{count}}", state.Count.ToString());
                body = Encoding.UTF8.GetBytes(html);
            }
            else
            {
                body = await File.ReadAllBytesAsync(filePath, ct);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Не удалось прочитать {nameFile}: {ex.Message}");
            await WriteResponseAsync(stream, "500 Internal Server Error", "text/plain; charset=utf-8", "Не удалось загрузить страницу."u8.ToArray(), ct);
            return;
        }
        
        await WriteResponseAsync(stream, "200 OK", "text/html; charset=utf-8", body, ct);
    }

    private static async Task<string?> ReadHeaderAsync(NetworkStream stream, CancellationToken ct)
    {
        byte[] buffer = new byte[1024];
        List<byte> header = new List<byte>();
        bool headerComplete = false;
        
        do
        {
            int count = await stream.ReadAsync(buffer.AsMemory(), ct);      // .AsMemory аналог (buffer, 0, buffer.Length); ReadAsync записывает сами байты в buffer, а в конце возвращает кол-во записанных байтов

            if (count == 0) return null;

            for (int i = 0; i < count; i++)
            {
                header.Add(buffer[i]);

                if (header.Count >= 4 && header[^1] == (byte)'\n' 
                                      && header[^2] == (byte)'\r' 
                                      && header[^3] == (byte)'\n' 
                                      && header[^4] == (byte)'\r')
                {
                    headerComplete = true;
                    break;
                }
            }
        } 
        while (!headerComplete);

        return Encoding.ASCII.GetString(header.ToArray());
    }
    
    private static async Task WriteResponseAsync(NetworkStream stream, string status, string contentType, byte[] body, CancellationToken ct)
    {
        string headers =
            $"HTTP/1.1 {status}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Connection: close\r\n\r\n";

        await stream.WriteAsync(Encoding.ASCII.GetBytes(headers), ct);
        await stream.WriteAsync(body, ct);
    }

    private CancellationTokenSource CreateCancellationTokenSource(out ConsoleCancelEventHandler handler)
    {
        CancellationTokenSource source = new CancellationTokenSource();

        handler = (_, e) =>
        {
            e.Cancel = true;
            source.Cancel();
        };

        Console.CancelKeyPress += handler;
        
        return source;
    }
}