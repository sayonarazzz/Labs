using FileManager.Core;
using FileManager.Core.Contracts;
using FileManager.Infrastructure;
using FileManager.UI;

ICentralSystem centralSystem = new CentralSystem(new DriveProvider(), new DirectoryProvider(), new FileProvider());
Application application = new Application(centralSystem, new DataView(), new OptionView());

application.Start();