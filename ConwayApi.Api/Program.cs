using ConwayApi.Api.Endpoints;
using ConwayApi.Api.Middleware;
using ConwayApi.Repositories;
using ConwayApi.Services;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddExceptionHandler<BoardStorageExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Configure board storage directory
var configuredBoardDirectory = builder.Configuration["BoardStorage:Directory"];
var boardDirectory = string.IsNullOrWhiteSpace(configuredBoardDirectory)
    ? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Boards")
    : Path.GetFullPath(configuredBoardDirectory, builder.Environment.ContentRootPath);

// Add services
builder.Services.AddSingleton<IBoardRepository>(new JsonBoardRepository(boardDirectory));
builder.Services.AddScoped<IBoardService, BoardService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Map the board end points
app.MapBoardEndpoints();

app.Run();
