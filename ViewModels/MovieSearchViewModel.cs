using MovieSearchThingyMVC.Models;
namespace MovieSearchThingyMVC.ViewModels
{
    public class MovieSearchViewModel   
    {
        public string SearchQuery { get; set; }
        public List<string> LastSearches { get; set; } = new();
        public List<MovieSearchResult> SearchResults { get; set; }
        public MovieDetail SelectedMovie { get; set; }
        public string SelectedImdbId { get; set; }
    }
}
