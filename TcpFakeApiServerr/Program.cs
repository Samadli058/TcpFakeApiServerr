using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TcpFakeApiServerr.DataAccess;
using TcpFakeApiServerr.Repository;

Console.Title = "Fake webAPI";

var ip = IPAddress.Any;
var listener = new TcpListener(ip, 27005);

using (var db = new StepDBContext())
{
    db.Database.EnsureCreated();

    if (!db.Products.Any())
    {
        db.Products.Add(new TcpFakeApiServerr.Entities.Product
        {
            Id = 1,
            Name = "iPhone",
            Price = 2500
        });

        db.Products.Add(new TcpFakeApiServerr.Entities.Product
        {
            Id = 2,
            Name = "Samsung",
            Price = 1800
        });

        db.Products.Add(new TcpFakeApiServerr.Entities.Product
        {
            Id = 3,
            Name = "Xiaomi",
            Price = 900
        });

        db.SaveChanges();
    }
}
listener.Start();

Console.WriteLine("Fake TCP rest API server started");
Console.WriteLine("127.0.0.1:27001/products");
Console.WriteLine("127.0.0.1:27001/products/2");

while (true)
{
    var client = await listener.AcceptTcpClientAsync();

    _ = Task.Run(async () =>
    {
        await HandleClientAsync(client);
    });
}

async Task HandleClientAsync(TcpClient client)
{
    using (client)
    {
        await using (var stream = client.GetStream())
        {
            var buffer = new byte[8192];
            var count = await stream.ReadAsync(buffer);
            var rawRequest = Encoding.UTF8.GetString(buffer, 0, count);

            Console.WriteLine("========== REQUEST ==========");
            Console.WriteLine(rawRequest);

            var request = HttpRequest.Parse(rawRequest);
            var response = await Router.HandleAsync(request);

            var bytes = Encoding.UTF8.GetBytes(response);
            await stream.WriteAsync(bytes);
        }
    }
}

public class HttpRequest
{
    public string? Method { get; set; }
    public string? Path { get; set; }
    public string? Body { get; set; }

    public static HttpRequest Parse(string raw)
    {
        var lines = raw.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        var firstLine = lines[0].Trim();
        var parts = firstLine.Split(' ', 2);

        var body = lines.Length > 1
            ? string.Join('\n', lines.Skip(1))
            : "";

        return new HttpRequest
        {
            Method = parts[0].Trim().ToUpper(),
            Path = parts.Length > 1 ? parts[1].Trim() : "",
            Body = body.Trim()
        };
    }
}

public static class HttpResponse
{
    public static string Json(object data)
    {
        return JsonSerializer.Serialize(data, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }
}

public static class Router
{
    public static async Task<string> HandleAsync(HttpRequest request)
    {
        var context = new StepDBContext();
        var repo = new ProductRepository(context);

        if (request.Method == "GET" && request.Path == "/products")
        {
            var products = repo.GetAll();
            return HttpResponse.Json(products);
        }

        if (request.Method == "GET" && request.Path != null && request.Path.StartsWith("/products/"))
        {
            var idText = request.Path.Replace("/products/", "");

            if (!int.TryParse(idText, out var id))
            {
                return HttpResponse.Json(new { message = "invalid product id" });
            }

            var product = repo.GetById(id);

            if (product == null)
            {
                return HttpResponse.Json(new { message = "product not found" });
            }

            return HttpResponse.Json(product);
        }

        if (request.Method == "DELETE" && request.Path != null && request.Path.StartsWith("/products/"))
        {
            var idText = request.Path.Replace("/products/", "");

            if (!int.TryParse(idText, out var id))
            {
                return HttpResponse.Json(new { message = "invalid product id" });
            }

            var product = repo.GetById(id);

            if (product == null)
            {
                return HttpResponse.Json(new { message = "product not found" });
            }

            repo.Delete(product);
            
            return HttpResponse.Json(new { message = "product deleted" });
        }

        return HttpResponse.Json(new { message = "not found" });
    }
}