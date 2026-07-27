
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Play.Catalog.Service;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Features.Items;
using Play.Catalog.Service.Repositories;
using Play.Catalog.Service.Features;

// Store/compare Guids as strings so raw Guid filter values (e.g. Eq("_id", id))
// match the string-represented _id and don't throw under MongoDB.Driver 3.x.
BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
// builder.Services.AddSingleton<IRepository<Item>, InMemRepository<Item>>();

builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection(nameof(MongoDbSettings)));

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(settings.ConnectionString);
});

builder.Services.AddSingleton<IMongoDatabase>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase(settings.DatabaseName);
});

builder.Services.AddSingleton<IRepository<Item>>(sp =>
{
    var database = sp.GetRequiredService<IMongoDatabase>();
    var collection = database.GetCollection<Item>("items");
    return new MongoRepository<Item>(collection);
});

var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}


app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (ValidationException ex)
    {
        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        var problemDetails = new HttpValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(problemDetails);
    }
});

var items = app.MapGroup("/items");

items.MapPost("/", async (CreateItem.Command command, IMediator mediator) => {
    var result = await mediator.Send(command);
    return Results.Created($"/items/{result.Id}", result);
});

items.MapGet("/", async (IMediator mediator) => {
    var result = await mediator.Send(new GetItems.Query());
    return Results.Ok(result);
});

items.MapGet("/{id:guid}", async (Guid id, IMediator mediator) => {
    var result = await mediator.Send(new GetItemById.Query(id));
    return result is null ? Results.NotFound() : Results.Ok(result);
});

items.MapPut("/{id:guid}", async (Guid id, UpdateItem.Command body, IMediator mediator) => {
    var command = body with { Id = id };
    var updated = await mediator.Send(command);
    return updated ? Results.NoContent() : Results.NotFound();
});

items.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) => {
    var deleted = await mediator.Send(new DeleteItem.Command(id));
    return deleted ? Results.NoContent() : Results.NotFound();
});
app.Run();

