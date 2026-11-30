var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("turpinverse-web", "../Turpinverse.Web/Turpinverse.Web.csproj");

builder.Build().Run();
