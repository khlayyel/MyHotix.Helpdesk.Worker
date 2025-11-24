using MyHotix.Helpdesk.Infrastructure;
using MyHotix.Helpdesk.Worker;
using MyHotix.Helpdesk.Worker.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<WorkerSettings>(builder.Configuration.GetSection("WorkerSettings"));
builder.Services.Configure<DispatcherSettings>(builder.Configuration.GetSection("DispatcherSettings"));
builder.Services.AddHostedService<EmailCollectorWorker>();
builder.Services.AddHostedService<ClaimDispatcherWorker>();

var host = builder.Build();
host.Run();

