using System.Text;

const string text = "Hello, world!";
byte[] bytes = Encoding.UTF8.GetBytes(text);

Console.WriteLine($"Text: {text}");
Console.WriteLine($"Hash: {SimpleHash.ComputeHash(bytes)}");
