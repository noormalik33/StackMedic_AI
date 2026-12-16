var builder=WebApplication.CreateBuilder(args);var app=builder.Build();
app.MapGet("/api/demo/success",()=>Results.Ok(new{message="Demo successful"}));
app.MapGet("/api/demo/validation",()=>Results.BadRequest(new{error="Simulated missing field"}));
app.MapGet("/api/demo/unauthorized",()=>Results.Unauthorized());
app.MapGet("/api/demo/forbidden",()=>Results.StatusCode(403));
app.MapGet("/api/demo/not-found",()=>Results.NotFound());
app.MapGet("/api/demo/server-error",()=>Results.Problem("Simulated failure",statusCode:500));
app.MapPost("/api/demo/echo",(HttpRequest request)=>Results.Ok(new{message="Demo echo",contentType=request.ContentType}));
app.MapGet("/api/demo/slow",async()=>{await Task.Delay(2000);return Results.Ok(new{message="Delayed demo"});});app.Run();
