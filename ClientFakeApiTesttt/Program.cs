using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClientFakeApiTest
 {
     public class FakeHttpClient
     {
         private readonly string _host;
         private readonly int _port;
        public FakeHttpClient(string host, int port)
         {
             _host = host;
             _port = port;
         }
        
        public async Task<FakeHttpResponse> SendAsync(string method,string path, object? body = null)
         {
             var client = new TcpClient();
             await client.ConnectAsync(IPAddress.Parse(_host), _port);
            await using var stream = client.GetStream();
            var requestText = $"{method} {path}";//GET products
            if(body is not null)
             {
                 var json = JsonSerializer.Serialize(body);
                 requestText += "\n" + json;
             }
            var requestBytes = Encoding.UTF8.GetBytes(requestText);
 
            Console.WriteLine("\n---- RAW TCP REQUEST ----");
            Console.WriteLine(requestText);
 
            await stream.WriteAsync(requestBytes);
 
            var buffer = new byte[8192];
            var count = await stream.ReadAsync(buffer);
            var responseText = Encoding.UTF8.GetString(buffer, 0, count);
 
            return new FakeHttpResponse
             {
                 Raw = responseText
             };

         }
 
    }
 
    public class FakeHttpResponse
     {
         public string Raw { get; set; }
     }

     public class Program
     {
         static FakeHttpClient client = new FakeHttpClient("172.20.30.38", 27005);
         static async Task Main(string[] args)
         {
            while (true)
             {
                 Console.WriteLine();
                 Console.WriteLine("MINI Fake Postman Client");
                 Console.WriteLine("1. GET /products");
                 Console.WriteLine("2. GET /products/{id}");
                 Console.WriteLine("3. POST /products");
                 Console.WriteLine("4. PUT /products");
                 Console.WriteLine("5. DELETE /products/{id}");
                 Console.WriteLine("0. Exit");
                Console.WriteLine("Choose: ");
                var choice = Console.ReadLine();
                 if (choice == "0")
                 {
                     break;
                 }
                try
                 {
                     switch (choice)
                     {
                         case "1":
                             {
                                 await SendAsync("GET", "/products");
                                 break;
                             }
                         case "2":
                         {
                             Console.WriteLine("1. Product ID :");
                             var getId = Console.ReadLine();
                             await SendAsync("GET", "/products/{id}");
                             break;
                         }

                         case "5":
                         {
                             Console.WriteLine("5. Delete Product ID :");
                             var deleteId = Console.ReadLine();
                             await SendAsync("DELETE", "/products/{id}");
                             break;
                         }
                         
                         default: 
                             break;
                     }

                 }

                 catch (Exception ex)
                 {
                     Console.WriteLine(ex.Message);
                 }

             }

         }
 
        private static async Task SendAsync(string method, string path,object?body=null)
         { 
             var response = await client.SendAsync(method, path, body); 
             Console.WriteLine();
             Console.WriteLine("------ RESPONSE RAW -------");
             Console.WriteLine(response.Raw);

         }

     }

 }