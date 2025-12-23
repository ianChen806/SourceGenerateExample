namespace SourceGenerateExample;

class Program
{
    static void Main(string[] args)
    {
        var result = Generated.Hello.Greet();
        Console.WriteLine(result);

        var person = new Person();
        person.Name = "test";
        Console.WriteLine(person.Name);
    }
}