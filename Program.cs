

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var users = new List<User>();
var usersById = new Dictionary<int, User>();
var nextId = 1;


// Validate user data
bool IsValidUser(User user)
{
    if (string.IsNullOrWhiteSpace(user.FirstName)) return false;
    if (string.IsNullOrWhiteSpace(user.LastName)) return false;
    if (string.IsNullOrWhiteSpace(user.Email)) return false;
    if (!user.Email.Contains("@")) return false;

    return true;
}
// Error Handling
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Unhandled Exception: {ex.Message}");

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync("{\"error\": \"Internal server error\"}");
    }
});

// Auth Stuff
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.TryGetValue("Authorization", out var token))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Unauthorized");
        return;
    }
    if (token != "Bearer super-secret-token-prod")
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Unauthorized");
        return;
    }
    await next();
});

// Logging Middleware
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var path = context.Request.Path;
    Console.WriteLine($"Incoming Request: {method} {path}");
    await next();

    var statusCode = context.Response.StatusCode;
    Console.WriteLine($"Response Status Code: {statusCode}");
});


//Endpoints
// Get All Users
app.MapGet("/users", () => users);
// Get User by ID
app.MapGet("/users/{id}", (int id) =>
{
    try
    {
        if (usersById.TryGetValue(id, out var user))
            return Results.Ok(user);

        return Results.NotFound();
    }
    catch (Exception)
    {
        return Results.Problem("An unexpected error occurred.");
    }
});

// Create a new User
app.MapPost("/users", (User user) =>
{
    try
    {
        if (!IsValidUser(user))
            return Results.BadRequest("Invalid user data.");

        user.Id = nextId++;
        users.Add(user);
        usersById[user.Id] = user;
        return Results.Created($"/users/{user.Id}", user);
    }
    catch (Exception)
    {
        return Results.Problem("An unexpected error occurred while creating the user.");
    }
});

// Update an existing User
app.MapPut("/users/{id}", (int id, User updated) =>
{
    try
    {
        if (!IsValidUser(updated))
            return Results.BadRequest("Invalid user data.");

        if (!usersById.TryGetValue(id, out var existing))
            return Results.NotFound();

        existing.FirstName = updated.FirstName;
        existing.LastName = updated.LastName;
        existing.Email = updated.Email;

        return Results.Ok(existing);
    }
    catch (Exception)
    {
        return Results.Problem("An unexpected error occurred while updating the user.");
    }
});

// Delete a User
app.MapDelete("/users/{id}", (int id) =>
{
    try
    {
        if (!usersById.TryGetValue(id, out var user))
            return Results.NotFound();

        users.Remove(user);
        usersById.Remove(id);

        return Results.NoContent();
    }
    catch (Exception)
    {
        return Results.Problem("An unexpected error occurred while deleting the user.");
    }
});

app.Run();
