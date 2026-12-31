import AppKit
import CoreText
import SwiftUI

enum Movement: String, Codable, CaseIterable {
    case classical, byzantine, medieval, renaissance, mannerism, baroque, rococo, neoclassical
    case romanticism, realism, preraphaelite, impressionism, neoimpressionism, postimpressionism
    case symbolism, artNouveau, fauvism, expressionism, cubism, futurism, dada, surrealism
    case abstraction, artDeco, popArt, minimalism, ottoman, persian, chinese, japanese, gallery

    var theme: PeriodTheme {
        switch self {
        case .classical: return .init("Antik Yunan ve Roma", "Palatino-Roman", 0x302722, 0xE5C092, .reed)
        case .byzantine: return .init("Bizans", "Cochin", 0x25283D, 0xF1C56E, .mosaic)
        case .medieval: return .init("Orta Çağ", "HoeflerText-Regular", 0x33253B, 0xEFC177, .mosaic)
        case .renaissance: return .init("Rönesans", "Palatino-Roman", 0x392B21, 0xE4C28D, .double)
        case .mannerism: return .init("Maniyerizm", "Cochin", 0x342837, 0xD7B7DF, .reed)
        case .baroque: return .init("Barok", "Baskerville", 0x2D1B1D, 0xE6AF61, .double)
        case .rococo: return .init("Rokoko", "Didot", 0x3F2B36, 0xF3C0CB, .petal)
        case .neoclassical: return .init("Neoklasisizm", "BodoniSvtyTwoITCTT-Book", 0x313538, 0xE8DCCE, .reed)
        case .romanticism: return .init("Romantizm", "Baskerville-Italic", 0x202A37, 0xBACEE7, .fiber)
        case .realism: return .init("Realizm", "Georgia", 0x342B22, 0xD9BC96, .fiber)
        case .preraphaelite: return .init("Pre-Raphaelite", "HoeflerText-Regular", 0x20322B, 0xD9C589, .petal)
        case .impressionism: return .init("Empresyonizm", "Cochin", 0x283443, 0xC9D7EF, .fiber)
        case .neoimpressionism: return .init("Neo-Empresyonizm", "AvenirNext-Medium", 0x27352F, 0xDDDD99, .mosaic)
        case .postimpressionism: return .init("Post-Empresyonizm", "IowanOldStyle-Roman", 0x222747, 0xF6CE7E, .reed)
        case .symbolism: return .init("Sembolizm", "HoeflerText-Italic", 0x34243E, 0xD7B9E4, .mosaic)
        case .artNouveau: return .init("Art Nouveau · Viyana Secession", "Baskerville-Italic", 0x353522, 0xE6CA79, .petal)
        case .fauvism: return .init("Fovizm", "AvenirNext-DemiBold", 0x452343, 0xF9B56C, .mosaic)
        case .expressionism: return .init("Ekspresyonizm", "AvenirNextCondensed-DemiBold", 0x3D2426, 0xF2A58E, .reed)
        case .cubism: return .init("Kübizm", "Futura-Medium", 0x403729, 0xD3C4AC, .mosaic)
        case .futurism: return .init("Fütürizm", "Futura-MediumItalic", 0x243139, 0xF7C28E, .reed)
        case .dada: return .init("Dada", "GillSans-Bold", 0x332E29, 0xDBCFBC, .reed)
        case .surrealism: return .init("Sürrealizm", "Didot-Italic", 0x252744, 0xE2B6CF, .fiber)
        case .abstraction: return .init("Soyut sanat", "AvenirNext-Medium", 0x302845, 0xE3C0FF, .mosaic)
        case .artDeco: return .init("Art Déco", "Copperplate", 0x191713, 0xDEB469, .double)
        case .popArt: return .init("Pop Art", "AvenirNext-Heavy", 0x342959, 0xFFCBDF, .mosaic)
        case .minimalism: return .init("Minimalizm", "HelveticaNeue-Light", 0x2A3032, 0xD7DFE2, .single)
        case .ottoman: return .init("Osmanlı · İznik", "Baskerville", 0x173D43, 0xD6AA67, .petal)
        case .persian: return .init("İran · Safevî minyatürü", "Cochin", 0x162C63, 0xDFA746, .double)
        case .chinese: return .init("Çin · Mürekkep resmi", "STSongti-SC-Regular", 0x373C30, 0xDFBD88, .fiber)
        case .japanese: return .init("Japonya · Edo", "Baskerville", 0x173744, 0xEED6AE, .reed)
        case .gallery: return .init("Galeri", "Georgia", 0x292623, 0xDFBE9A, .single)
        }
    }
}

struct PeriodTheme {
    enum Ornament { case single, double, reed, mosaic, fiber, petal }

    let name: String
    let face: String
    let ground: UInt32
    let highlight: UInt32
    let ornament: Ornament

    init(_ name: String, _ face: String, _ ground: UInt32, _ highlight: UInt32, _ ornament: Ornament) {
        self.name = name
        self.face = face
        self.ground = ground
        self.highlight = highlight
        self.ornament = ornament
    }

    var fontName: String { face.turkishFont(fallback: "Georgia") }
    var background: Color { Color(nsColor: color(ground)) }
    var accent: Color { Color(nsColor: color(highlight)) }

    func color(_ rgb: UInt32, alpha: CGFloat = 1) -> NSColor {
        NSColor(srgbRed: CGFloat((rgb >> 16) & 255) / 255, green: CGFloat((rgb >> 8) & 255) / 255,
                blue: CGFloat(rgb & 255) / 255, alpha: alpha)
    }
}

struct PeriodSurface: View {
    let theme: PeriodTheme

    var body: some View {
        Canvas { context, size in
            let spacing: CGFloat = theme.ornament == .petal ? 28 : 11
            var texture = Path()
            for x in stride(from: 0.0, to: size.width, by: spacing) {
                for y in stride(from: 0.0, to: size.height, by: spacing) {
                    switch theme.ornament {
                    case .single: break
                    case .double, .fiber:
                        let offset = CGFloat((Int(x + y) * 13) % 17)
                        texture.move(to: CGPoint(x: x, y: y + offset))
                        texture.addLine(to: CGPoint(x: x + 6, y: y + offset + 1))
                    case .reed:
                        texture.move(to: CGPoint(x: x, y: y))
                        texture.addLine(to: CGPoint(x: x, y: y + spacing))
                    case .mosaic:
                        texture.addRect(CGRect(x: x, y: y, width: 3, height: 3))
                    case .petal:
                        texture.addEllipse(in: CGRect(x: x, y: y - 5, width: 6, height: 14))
                        texture.addEllipse(in: CGRect(x: x - 4, y: y - 1, width: 14, height: 6))
                    }
                }
            }
            context.stroke(texture, with: .color(theme.accent.opacity(0.065)), lineWidth: 0.5)
        }
        .background(theme.background.gradient)
        .accessibilityHidden(true)
    }
}

struct PeriodFrame: View {
    let theme: PeriodTheme

    var body: some View {
        ZStack {
            Rectangle().strokeBorder(theme.accent.opacity(0.68), lineWidth: 1)
            if theme.ornament != .single {
                Rectangle().inset(by: 4)
                    .strokeBorder(theme.accent.opacity(0.36), style: StrokeStyle(
                        lineWidth: 1, dash: theme.ornament == .mosaic ? [2, 4] : []))
            }
        }
        .allowsHitTesting(false)
        .accessibilityHidden(true)
    }
}

extension String {
    func turkishFont(fallback: String) -> String {
        guard let face = NSFont(name: self, size: 16) else { return fallback }
        let font = CTFontCreateWithName(face.fontName as CFString, 16, nil)
        let characters = Array("ÇĞİÖŞÜçğıöşüÂâÎîÛû".utf16)
        var glyphs = [CGGlyph](repeating: 0, count: characters.count)
        return CTFontGetGlyphsForCharacters(font, characters, &glyphs, characters.count)
            ? face.fontName : fallback
    }
}

enum MuseumText {
    case explore, works, periods, settings, museum, artScreen, applying, apply, story, sources
    case museumRecord, imageSource, previous, next, search, empty, daily, scheduled
    case login, allow, personal, quit, language, lockFolder, wallpaperSettings, choose
    case applied, partial, unavailable, settingsFailed, notConfirmed, lockFailed
    case loginFailed, personalPartial

    var labels: (tr: String, fr: String, en: String) {
        switch self {
        case .explore: return ("Keşfet", "Découvrir", "Explore")
        case .works: return ("Eserler", "Œuvres", "Artworks")
        case .periods: return ("Dönemler", "Périodes", "Periods")
        case .settings: return ("Ayarlar", "Réglages", "Settings")
        case .museum: return ("WALLSEUM", "WALLSEUM", "WALLSEUM")
        case .artScreen: return ("Wallseum", "Wallseum", "Wallseum")
        case .applying: return ("Uygulanıyor…", "Application…", "Applying…")
        case .apply: return ("Duvar kâğıdı yap", "Définir le fond d’écran", "Set wallpaper")
        case .story: return ("Eserin hikâyesi ve anlamı", "Histoire et signification", "Story and meaning")
        case .sources: return ("Kaynakça", "Sources", "Sources")
        case .museumRecord: return ("Müze kaydı", "Notice du musée", "Museum record")
        case .imageSource: return ("Görsel kaynağı", "Source de l’image", "Image source")
        case .previous: return ("Önceki eser", "Œuvre précédente", "Previous artwork")
        case .next: return ("Sonraki eser", "Œuvre suivante", "Next artwork")
        case .search: return ("Eser veya sanatçı ara", "Rechercher une œuvre ou un artiste", "Search artworks or artists")
        case .empty: return ("Aramaya uygun eser bulunamadı.", "Aucune œuvre trouvée.", "No matching artworks.")
        case .daily: return ("Her gün değiştir", "Changer chaque jour", "Change daily")
        case .scheduled: return ("Sonraki değişim", "Prochain changement", "Next change")
        case .login: return ("Oturum açıldığında başlat", "Ouvrir à la connexion", "Open at login")
        case .allow: return ("Sistem Ayarları’nda izin ver", "Autoriser dans Réglages Système", "Allow in System Settings")
        case .personal: return ("Kişisel fotoğraf seç…", "Choisir une photo personnelle…", "Choose a personal photo…")
        case .quit: return ("Uygulamadan çık", "Quitter", "Quit")
        case .language: return ("Dil", "Langue", "Language")
        case .lockFolder: return ("Kilit ekranı klasörünü aç", "Afficher le dossier de l’écran verrouillé", "Show lock screen folder")
        case .wallpaperSettings: return ("Duvar kâğıdı ayarları", "Réglages du fond d’écran", "Wallpaper settings")
        case .choose: return ("Seç", "Choisir", "Choose")
        case .applied: return ("Duvar kâğıdı uygulandı.", "Fond d’écran appliqué.", "Wallpaper applied.")
        case .partial: return ("Görsel bazı ekranlara uygulanamadı.", "Impossible d’appliquer l’image à tous les écrans.", "The image could not be applied to every display.")
        case .unavailable: return ("Eser veya kullanılabilir ekran bulunamadı.", "Œuvre ou écran indisponible.", "Artwork or display unavailable.")
        case .settingsFailed: return ("Uygulamanın ayarları kaydedilemedi.", "Impossible d’enregistrer les réglages de l’application.", "Could not save the app settings.")
        case .notConfirmed: return ("macOS değişikliği doğrulamadı. Duvar kâğıdı ayarını kontrol et.", "macOS n’a pas confirmé le changement. Vérifiez les réglages du fond d’écran.", "macOS did not confirm the change. Check Wallpaper settings.")
        case .lockFailed: return ("Kilit ekranı görseli güncellenemedi.", "Impossible de mettre à jour l’image de l’écran verrouillé.", "Could not update the lock screen image.")
        case .loginFailed: return ("Oturum açma ayarı değiştirilemedi.", "Impossible de modifier l’ouverture à la connexion.", "Could not change the login setting.")
        case .personalPartial: return ("Kişisel görsel bazı ekranlara uygulanamadı.", "Impossible d’appliquer la photo personnelle à tous les écrans.", "The personal photo could not be applied to every display.")
        }
    }
}

enum MuseumLanguage: String, CaseIterable, Codable {
    case tr, fr, en

    var locale: Locale { Locale(identifier: rawValue) }

    /// Dil seçilmemişse bilgisayarın dili; Türkçe ya da Fransızca değilse İngilizce.
    static func system(_ preferred: [String] = Locale.preferredLanguages) -> MuseumLanguage {
        MuseumLanguage(rawValue: String((preferred.first ?? "").prefix(2))) ?? .en
    }

    var displayName: String {
        switch self {
        case .tr: return "Türkçe"
        case .fr: return "Français"
        case .en: return "English"
        }
    }

    subscript(_ text: MuseumText) -> String {
        let labels = text.labels
        switch self {
        case .tr: return labels.tr
        case .fr: return labels.fr
        case .en: return labels.en
        }
    }

    func name(_ movement: Movement) -> String {
        if self == .tr { return movement.theme.name }
        let names: (fr: String, en: String)
        switch movement {
        case .classical: names = ("Grèce et Rome antiques", "Ancient Greece and Rome")
        case .byzantine: names = ("Art byzantin", "Byzantine art")
        case .medieval: names = ("Moyen Âge", "Middle Ages")
        case .renaissance: names = ("Renaissance", "Renaissance")
        case .mannerism: names = ("Maniérisme", "Mannerism")
        case .baroque: names = ("Baroque", "Baroque")
        case .rococo: names = ("Rococo", "Rococo")
        case .neoclassical: names = ("Néoclassicisme", "Neoclassicism")
        case .romanticism: names = ("Romantisme", "Romanticism")
        case .realism: names = ("Réalisme", "Realism")
        case .preraphaelite: names = ("Préraphaélisme", "Pre-Raphaelitism")
        case .impressionism: names = ("Impressionnisme", "Impressionism")
        case .neoimpressionism: names = ("Néo-impressionnisme", "Neo-Impressionism")
        case .postimpressionism: names = ("Postimpressionnisme", "Post-Impressionism")
        case .symbolism: names = ("Symbolisme", "Symbolism")
        case .artNouveau: names = ("Art nouveau · Sécession viennoise", "Art Nouveau · Vienna Secession")
        case .fauvism: names = ("Fauvisme", "Fauvism")
        case .expressionism: names = ("Expressionnisme", "Expressionism")
        case .cubism: names = ("Cubisme", "Cubism")
        case .futurism: names = ("Futurisme", "Futurism")
        case .dada: names = ("Dada", "Dada")
        case .surrealism: names = ("Surréalisme", "Surrealism")
        case .abstraction: names = ("Art abstrait", "Abstract art")
        case .artDeco: names = ("Art déco", "Art Deco")
        case .popArt: names = ("Pop Art", "Pop Art")
        case .minimalism: names = ("Minimalisme", "Minimalism")
        case .ottoman: names = ("Art ottoman · İznik", "Ottoman art · İznik")
        case .persian: names = ("Iran · Miniature safavide", "Iran · Safavid miniature")
        case .chinese: names = ("Chine · Peinture à l’encre", "China · Ink painting")
        case .japanese: names = ("Japon · Époque d’Edo", "Japan · Edo period")
        case .gallery: names = ("Galerie", "Gallery")
        }
        return self == .fr ? names.fr : names.en
    }
}
