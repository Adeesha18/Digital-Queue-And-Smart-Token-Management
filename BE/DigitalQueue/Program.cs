using DigitalQueue.Configuration;

var builder = WebApplication.CreateBuilder(args);
var app = builder.BuildDigitalQueueApi();

if (args.Contains(ConfigKeys.ProvisionAdmin))
    return await AdminProvisioning.ProvisionAsync(app);

await app.RunAsync();
return 0;
