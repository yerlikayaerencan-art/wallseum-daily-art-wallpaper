// Metinler Mac sürümündeki Themes.swift ile aynıdır.
using System.Collections.Generic;

namespace Wallseum
{
    static class Texts
    {
        // tr, fr, en
        public static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>
        {
            { "explore", new[] { "Keşfet", "Découvrir", "Explore" } },
            { "works", new[] { "Eserler", "Œuvres", "Artworks" } },
            { "periods", new[] { "Dönemler", "Périodes", "Periods" } },
            { "settings", new[] { "Ayarlar", "Réglages", "Settings" } },
            { "museum", new[] { "WALLSEUM", "WALLSEUM", "WALLSEUM" } },
            { "artScreen", new[] { "Wallseum", "Wallseum", "Wallseum" } },
            { "applying", new[] { "Uygulanıyor…", "Application…", "Applying…" } },
            { "apply", new[] { "Duvar kâğıdı yap", "Définir le fond d’écran", "Set wallpaper" } },
            { "story", new[] { "Eserin hikâyesi ve anlamı", "Histoire et signification", "Story and meaning" } },
            { "sources", new[] { "Kaynakça", "Sources", "Sources" } },
            { "museumRecord", new[] { "Müze kaydı", "Notice du musée", "Museum record" } },
            { "imageSource", new[] { "Görsel kaynağı", "Source de l’image", "Image source" } },
            { "previous", new[] { "Önceki eser", "Œuvre précédente", "Previous artwork" } },
            { "next", new[] { "Sonraki eser", "Œuvre suivante", "Next artwork" } },
            { "search", new[] { "Eser veya sanatçı ara", "Rechercher une œuvre ou un artiste", "Search artworks or artists" } },
            { "empty", new[] { "Aramaya uygun eser bulunamadı.", "Aucune œuvre trouvée.", "No matching artworks." } },
            { "daily", new[] { "Her gün değiştir", "Changer chaque jour", "Change daily" } },
            { "scheduled", new[] { "Sonraki değişim", "Prochain changement", "Next change" } },
            { "login", new[] { "Oturum açıldığında başlat", "Ouvrir à la connexion", "Open at login" } },
            { "personal", new[] { "Kişisel fotoğraf seç…", "Choisir une photo personnelle…", "Choose a personal photo…" } },
            { "quit", new[] { "Uygulamadan çık", "Quitter", "Quit" } },
            { "language", new[] { "Dil", "Langue", "Language" } },
            { "lockFolder", new[] { "Kilit ekranı klasörünü aç", "Afficher le dossier de l’écran verrouillé", "Show lock screen folder" } },
            { "wallpaperSettings", new[] { "Duvar kâğıdı ayarları", "Réglages du fond d’écran", "Wallpaper settings" } },
            { "choose", new[] { "Seç", "Choisir", "Choose" } },
            { "applied", new[] { "Duvar kâğıdı uygulandı.", "Fond d’écran appliqué.", "Wallpaper applied." } },
            { "partial", new[] { "Görsel bazı ekranlara uygulanamadı.", "Impossible d’appliquer l’image à tous les écrans.", "The image could not be applied to every display." } },
            { "unavailable", new[] { "Eser veya kullanılabilir ekran bulunamadı.", "Œuvre ou écran indisponible.", "Artwork or display unavailable." } },
            { "settingsFailed", new[] { "Uygulamanın ayarları kaydedilemedi.", "Impossible d’enregistrer les réglages de l’application.", "Could not save the app settings." } },
            { "notConfirmed", new[] { "Windows değişikliği doğrulamadı. Duvar kâğıdı ayarını kontrol et.", "Windows n’a pas confirmé le changement. Vérifiez les réglages du fond d’écran.", "Windows did not confirm the change. Check Wallpaper settings." } },
            { "lockFailed", new[] { "Kilit ekranı görseli güncellenemedi.", "Impossible de mettre à jour l’image de l’écran verrouillé.", "Could not update the lock screen image." } },
            { "loginFailed", new[] { "Oturum açma ayarı değiştirilemedi.", "Impossible de modifier l’ouverture à la connexion.", "Could not change the login setting." } },
            { "personalPartial", new[] { "Kişisel görsel bazı ekranlara uygulanamadı.", "Impossible d’appliquer la photo personnelle à tous les écrans.", "The personal photo could not be applied to every display." } },
            { "open", new[] { "Aç", "Ouvrir", "Open" } },
            { "lockSettings", new[] { "Kilit ekranı ayarları", "Réglages de l’écran verrouillé", "Lock screen settings" } },
        };

        // Dönem sırası Mac sürümüyle aynıdır: tr, fr, en
        public static readonly Dictionary<string, string[]> Movements = new Dictionary<string, string[]>
        {
            { "classical", new[] { "Antik Yunan ve Roma", "Grèce et Rome antiques", "Ancient Greece and Rome" } },
            { "byzantine", new[] { "Bizans", "Art byzantin", "Byzantine art" } },
            { "medieval", new[] { "Orta Çağ", "Moyen Âge", "Middle Ages" } },
            { "renaissance", new[] { "Rönesans", "Renaissance", "Renaissance" } },
            { "mannerism", new[] { "Maniyerizm", "Maniérisme", "Mannerism" } },
            { "baroque", new[] { "Barok", "Baroque", "Baroque" } },
            { "rococo", new[] { "Rokoko", "Rococo", "Rococo" } },
            { "neoclassical", new[] { "Neoklasisizm", "Néoclassicisme", "Neoclassicism" } },
            { "romanticism", new[] { "Romantizm", "Romantisme", "Romanticism" } },
            { "realism", new[] { "Realizm", "Réalisme", "Realism" } },
            { "preraphaelite", new[] { "Pre-Raphaelite", "Préraphaélisme", "Pre-Raphaelitism" } },
            { "impressionism", new[] { "Empresyonizm", "Impressionnisme", "Impressionism" } },
            { "neoimpressionism", new[] { "Neo-Empresyonizm", "Néo-impressionnisme", "Neo-Impressionism" } },
            { "postimpressionism", new[] { "Post-Empresyonizm", "Postimpressionnisme", "Post-Impressionism" } },
            { "symbolism", new[] { "Sembolizm", "Symbolisme", "Symbolism" } },
            { "artNouveau", new[] { "Art Nouveau · Viyana Secession", "Art nouveau · Sécession viennoise", "Art Nouveau · Vienna Secession" } },
            { "fauvism", new[] { "Fovizm", "Fauvisme", "Fauvism" } },
            { "expressionism", new[] { "Ekspresyonizm", "Expressionnisme", "Expressionism" } },
            { "cubism", new[] { "Kübizm", "Cubisme", "Cubism" } },
            { "futurism", new[] { "Fütürizm", "Futurisme", "Futurism" } },
            { "dada", new[] { "Dada", "Dada", "Dada" } },
            { "surrealism", new[] { "Sürrealizm", "Surréalisme", "Surrealism" } },
            { "abstraction", new[] { "Soyut sanat", "Art abstrait", "Abstract art" } },
            { "artDeco", new[] { "Art Déco", "Art déco", "Art Deco" } },
            { "popArt", new[] { "Pop Art", "Pop Art", "Pop Art" } },
            { "minimalism", new[] { "Minimalizm", "Minimalisme", "Minimalism" } },
            { "ottoman", new[] { "Osmanlı · İznik", "Art ottoman · İznik", "Ottoman art · İznik" } },
            { "persian", new[] { "İran · Safevî minyatürü", "Iran · Miniature safavide", "Iran · Safavid miniature" } },
            { "chinese", new[] { "Çin · Mürekkep resmi", "Chine · Peinture à l’encre", "China · Ink painting" } },
            { "japanese", new[] { "Japonya · Edo", "Japon · Époque d’Edo", "Japan · Edo period" } },
            { "gallery", new[] { "Galeri", "Galerie", "Gallery" } },
        };
    }
}
