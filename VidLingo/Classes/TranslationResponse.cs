
using Newtonsoft.Json;


namespace VidLingo.Classes
{
    public class TranslationResponse
    {
        [JsonProperty("translatedText")]
        public string TranslatedText { get; set; }

        [JsonProperty("alternatives")]
        public List<string> Alternatives { get; set; }
    }
}
