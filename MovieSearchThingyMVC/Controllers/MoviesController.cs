using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MovieSearchThingyMVC.Models;
using MovieSearchThingyMVC.ViewModels;

public class MoviesController : Controller
{
    private readonly ILogger<MoviesController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private const string ApiKey = "f518d0fe";
    private const string OmdbApiUrl = "http://www.omdbapi.com/";

    public MoviesController(ILogger<MoviesController> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var model = new MovieSearchViewModel();
        model.LastSearches = LoadLastSearches();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Search(MovieSearchViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.SearchQuery))
        {
            SaveSearchQuery(model.SearchQuery);
            var client = _httpClientFactory.CreateClient();
            var url = $"{OmdbApiUrl}?apikey={ApiKey}&s={Uri.EscapeDataString(model.SearchQuery)}";
            var response = await client.GetStringAsync(url);
            var result = JsonSerializer.Deserialize<MovieSearchResponse>(response);
            model.SearchResults = result?.Search ?? new List<MovieSearchResult>();
        }
        model.LastSearches = LoadLastSearches();
        return View("Index", model);
    }

    [HttpPost]
    public async Task<IActionResult> Details(MovieSearchViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.SelectedImdbId))
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"{OmdbApiUrl}?apikey={ApiKey}&i={Uri.EscapeDataString(model.SelectedImdbId)}&plot=full";
            var response = await client.GetStringAsync(url);
            model.SelectedMovie = JsonSerializer.Deserialize<MovieDetail>(response);
        }
        model.LastSearches = LoadLastSearches();
        return View("Index", model);
    }

    private void SaveSearchQuery(string query)
    {
        var searches = HttpContext.Session.GetString("LastSearches");
        var list = string.IsNullOrEmpty(searches) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(searches);
        list.Remove(query);
        list.Insert(0, query);
        if (list.Count > 5) list = list.Take(5).ToList();
        HttpContext.Session.SetString("LastSearches", JsonSerializer.Serialize(list));
    }

    private List<string> LoadLastSearches()
    {
        var searches = HttpContext.Session.GetString("LastSearches");
        return string.IsNullOrEmpty(searches) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(searches);
    }
}