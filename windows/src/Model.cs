using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Wallseum
{
    [DataContract]
    sealed class ArtworkSource
    {
        [DataMember(Name = "title")] public string Title;
        [DataMember(Name = "publisher")] public string Publisher;
        [DataMember(Name = "url")] public string Url;
    }

    [DataContract]
    sealed class Artwork
    {
        [DataMember(Name = "id")] public int Id;
        [DataMember(Name = "title")] public string PlainTitle;
        [DataMember(Name = "titles")] public Dictionary<string, string> Titles;
        [DataMember(Name = "artist")] public string PlainArtist;
        [DataMember(Name = "artists")] public Dictionary<string, string> Artists;
        [DataMember(Name = "year")] public string PlainYear;
        [DataMember(Name = "years")] public Dictionary<string, string> Years;
        [DataMember(Name = "note")] public string PlainNote;
        [DataMember(Name = "notes")] public Dictionary<string, string> Notes;
        [DataMember(Name = "museum")] public string Museum;
        [DataMember(Name = "storySource")] public string StorySource;
        [DataMember(Name = "sources")] public List<ArtworkSource> Sources;
        [DataMember(Name = "movement")] public string Movement;

        static string Pick(Dictionary<string, string> all, string language, string plain)
        {
            string value;
            return all != null && all.TryGetValue(language, out value) ? value : plain;
        }

        public string Title(string language) { return Pick(Titles, language, PlainTitle); }
        public string Artist(string language) { return Pick(Artists, language, PlainArtist); }
        public string Year(string language) { return Pick(Years, language, PlainYear); }
        public string Note(string language) { return Pick(Notes, language, PlainNote); }

        public string Image { get { return Path.Combine(Store.Data, "Art", Id + ".jpg"); } }
        public string Preview
        {
            get
            {
                var small = Path.Combine(Store.Data, "Previews", Id + "-preview.jpg");
                return File.Exists(small) ? small : Image;
            }
        }
    }

    [DataContract]
    sealed class Settings
    {
        [DataMember(Name = "automatic")] public bool Automatic;
        [DataMember(Name = "language")] public string Language;
        // UTC, ISO 8601
        [DataMember(Name = "nextChange", EmitDefaultValue = false)] public string NextChangeText;
        [DataMember(Name = "active", EmitDefaultValue = false)] public int? Active;
        // İlk değişiklikten önceki duvar kâğıdının kopyası
        [DataMember(Name = "original", EmitDefaultValue = false)] public string Original;

        public DateTime? NextChange
        {
            get
            {
                DateTime value;
                return DateTime.TryParse(NextChangeText, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind, out value) ? value.ToUniversalTime() : (DateTime?)null;
            }
            set
            {
                NextChangeText = value.HasValue
                    ? value.Value.ToUniversalTime().ToString("o", System.Globalization.CultureInfo.InvariantCulture) : null;
            }
        }

        public Settings Copy() { return (Settings)MemberwiseClone(); }

        /// Yaz saati geçişinde de yerel saat aynı kalır.
        public static DateTime NextDate(DateTime utc) { return utc.ToLocalTime().AddDays(1).ToUniversalTime(); }
    }

    static class Store
    {
        public static readonly string Data = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Veri");

        static DataContractJsonSerializer Serializer(Type type)
        {
            return new DataContractJsonSerializer(type, new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
        }

        public static T Read<T>(string file)
        {
            using (var stream = File.OpenRead(file)) return (T)Serializer(typeof(T)).ReadObject(stream);
        }

        public static void Write(string file, object value)
        {
            Replace(file, staging =>
            {
                using (var stream = File.Create(staging)) Serializer(value.GetType()).WriteObject(stream, value);
            });
        }

        /// Yarım kalan yazma eski dosyayı bozmaz.
        public static void Replace(string file, Action<string> write)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var staging = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                write(staging);
                for (var attempt = 0; ; attempt++)
                {
                    try
                    {
                        if (File.Exists(file)) File.Replace(staging, file, null);
                        else File.Move(staging, file);
                        return;
                    }
                    // Kilit ekranı gösterisi dosyayı kısa süre açık tutabilir.
                    catch (IOException) { if (attempt == 4) throw; System.Threading.Thread.Sleep(150); }
                }
            }
            finally { if (File.Exists(staging)) File.Delete(staging); }
        }
    }
}
