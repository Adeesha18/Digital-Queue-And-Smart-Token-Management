using DigitalQueue.Configuration;

var builder = WebApplication.CreateBuilder(args);
var app = builder.BuildDigitalQueueApi();

if (args.Contains("--provision-admin"))
    return await AdminProvisioning.ProvisionAsync(app);

await app.RunAsync();
return 0;
