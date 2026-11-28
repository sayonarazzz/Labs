using FileManager.Core;
using FileManager.Core.Contracts;
using FileManager.Infrastructure;
using FileManager.UI;

class Program
{
    static void Main(string[] args)
    {
        ICentralSystem centralSystem = new CentralSystem(new DriveProvider(), new DirectoryProvider(), new FileProvider());
        Application application = new Application(centralSystem, new DataView(), new OptionView());

        application.Start();
    }
}