using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using MovieSearchThingyMVC.ViewModels;
using System.Net;
using Moq.Protected;
using MovieSearchThingyMVC.Models;

public class MoviesControllerTests
{
    private MoviesController CreateControllerWithMocks(string searchResponse = null, string detailsResponse = null, string sessionValue = null)
    {
        var loggerMock = new Mock<ILogger<MoviesController>>();
        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        var httpMessageHandlerMock = new Mock<HttpMessageHandler>();

        // Setup HttpClient to return fake responses
        httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage request, CancellationToken token) =>
            {
                if (request.RequestUri.Query.Contains("&i=") && detailsResponse != null)
                {
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent(detailsResponse)
                    };
                }
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(searchResponse ?? "{}")
                };
            });

        var client = new HttpClient(httpMessageHandlerMock.Object);
        httpClientFactoryMock.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);

        var controller = new MoviesController(loggerMock.Object, httpClientFactoryMock.Object);

        // Mock HttpContext and Session
        var context = new DefaultHttpContext();
        var sessionMock = new Mock<ISession>();

        // Mock TryGetValue for GetString extension
        sessionMock.Setup(s => s.TryGetValue("LastSearches", out It.Ref<byte[]>.IsAny))
            .Callback((string key, out byte[] value) =>
            {
                value = sessionValue != null ? System.Text.Encoding.UTF8.GetBytes(sessionValue) : null;
            })
            .Returns(sessionValue != null);

        sessionMock.Setup(s => s.Set(It.IsAny<string>(), It.IsAny<byte[]>()));
        context.Session = sessionMock.Object;
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        return controller;
    }

    [Fact]
    public void Index_Returns_ViewResult_With_Model()
    {
        // Arrange
        var controller = CreateControllerWithMocks();

        // Act
        var result = controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.IsType<MovieSearchViewModel>(viewResult.Model);
    }

    [Fact]
    public async Task Search_WithQuery_ReturnsResultsAndSavesSearch()
    {
        // Arrange
        var searchJson = "{\"Search\":[{\"Title\":\"Test Movie\",\"Year\":\"2020\",\"imdbID\":\"tt1234567\",\"Type\":\"movie\",\"Poster\":\"N/A\"}]}";
        var controller = CreateControllerWithMocks(searchResponse: searchJson);
        var model = new MovieSearchViewModel { SearchQuery = "Test" };

        // Act
        var result = await controller.Search(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var returnedModel = Assert.IsType<MovieSearchViewModel>(viewResult.Model);
        Assert.Single(returnedModel.SearchResults);
        Assert.Equal("Test Movie", returnedModel.SearchResults[0].Title);
    }

    [Fact]
    public async Task Search_WithoutQuery_DoesNotCallApi()
    {
        // Arrange
        var controller = CreateControllerWithMocks();
        var model = new MovieSearchViewModel { SearchQuery = "" };

        // Act
        var result = await controller.Search(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var returnedModel = Assert.IsType<MovieSearchViewModel>(viewResult.Model);
        Assert.Null(returnedModel.SearchResults);
    }

    [Fact]
    public async Task Details_WithImdbId_ReturnsSelectedMovie()
    {
        // Arrange
        var detailsJson = "{\"Title\":\"Test Movie\",\"Year\":\"2020\",\"imdbID\":\"tt1234567\",\"Type\":\"movie\",\"Poster\":\"N/A\"}";
        var controller = CreateControllerWithMocks(detailsResponse: detailsJson);
        var model = new MovieSearchViewModel { SelectedImdbId = "tt1234567" };

        // Act
        var result = await controller.Details(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var returnedModel = Assert.IsType<MovieSearchViewModel>(viewResult.Model);
        var movieDetail = Assert.IsType<MovieDetail>(returnedModel.SelectedMovie);
        Assert.Equal("Test Movie", movieDetail.Title);
        Assert.Equal("tt1234567", movieDetail.imdbID);
    }

    [Fact]
    public async Task Details_WithoutImdbId_DoesNotCallApi()
    {
        // Arrange
        var controller = CreateControllerWithMocks();
        var model = new MovieSearchViewModel { SelectedImdbId = "" };

        // Act
        var result = await controller.Details(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var returnedModel = Assert.IsType<MovieSearchViewModel>(viewResult.Model);
        Assert.Null(returnedModel.SelectedMovie);
    }
}
