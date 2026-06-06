using System;
using System.IO;
using System.Reflection;

class Program
{
    static void Main()
    {
        string msbuildDir = "/usr/local/share/dotnet/packs/Microsoft.iOS.Sdk.net10.0_26.5/26.5.10280/tools/msbuild/net10.0";
        AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
        {
            string name = new AssemblyName(args.Name).Name;
            string path = Path.Combine(msbuildDir, name + ".dll");
            if (File.Exists(path)) return Assembly.LoadFrom(path);
            return null;
        };

        Assembly macIosAsm = Assembly.LoadFrom(Path.Combine(msbuildDir, "Xamarin.Apple.Tools.MaciOS.dll"));
        Type type = macIosAsm.GetType("Xamarin.MacDev.AppleSdkSettings");
        
        Console.WriteLine($"Triggering static constructor of AppleSdkSettings...");
        try
        {
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            Console.WriteLine("Static constructor executed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Static constructor threw exception:");
            Console.WriteLine(ex.ToString());
            if (ex.InnerException != null)
            {
                Console.WriteLine("Inner Exception:");
                Console.WriteLine(ex.InnerException.ToString());
            }
        }
    }
}
