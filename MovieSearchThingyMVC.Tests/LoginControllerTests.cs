using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MovieSearchThingyMVC.Controllers;
using MovieSearchThingyMVC.Data;
using MovieSearchThingyMVC.Models;
using Moq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

public class LoginControllerTests
{
    private LoginController CreateControllerWithConfigAndDb(string jwtKey = "this_is_a_very_long_test_secret_key_123")
    {
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["Jwt:Key"]).Returns(jwtKey);

        // Setup in-memory database and seed admin user
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb")
            .Options;
        var context = new ApplicationDbContext(options);

        // Seed admin user if not already present
        if (!context.Users.AnyAsync(u => u.Username == "admin").Result)
        {
            context.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("admin"))
            });
            context.SaveChanges();
        }

        var controller = new LoginController(configMock.Object, context);

        // Mock HttpContext for cookie handling
        var httpContext = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        return controller;
    }

    [Fact]
    public void Index_Returns_ViewResult()
    {
        var controller = CreateControllerWithConfigAndDb();

        var result = controller.Index();

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Authenticate_WithValidCredentials_ReturnsSuccessJson_AndSetsCookie()
    {
        var controller = CreateControllerWithConfigAndDb();

        var result = await controller.Authenticate("admin", "admin") as JsonResult;

        Assert.NotNull(result);
        Assert.True((bool)result.Value.GetType().GetProperty("success").GetValue(result.Value));

        // Check if Set-Cookie header contains jwt_token
        var setCookie = controller.HttpContext.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("jwt_token", setCookie);
    }

    [Fact]
    public async Task Authenticate_WithInvalidCredentials_ReturnsFailureJson()
    {
        var controller = CreateControllerWithConfigAndDb();

        var result = await controller.Authenticate("user", "wrong") as JsonResult;

        Assert.NotNull(result);
        Assert.False((bool)result.Value.GetType().GetProperty("success").GetValue(result.Value));
        Assert.Equal("Invalid credentials", result.Value.GetType().GetProperty("message").GetValue(result.Value));
    }

    [Fact]
    public void Logout_DeletesJwtTokenCookie_AndReturnsSuccessJson()
    {
        var controller = CreateControllerWithConfigAndDb();

        // Set a cookie first
        controller.Response.Cookies.Append("jwt_token", "sometoken");

        var result = controller.Logout() as JsonResult;

        Assert.NotNull(result);
        Assert.True((bool)result.Value.GetType().GetProperty("success").GetValue(result.Value));

        // Check if Set-Cookie header contains jwt_token deletion
        var setCookie = controller.HttpContext.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("jwt_token=; expires=", setCookie);
    }
}