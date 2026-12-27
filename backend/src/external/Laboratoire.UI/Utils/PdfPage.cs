using Rotativa.AspNetCore;

namespace Laboratoire.UI.Utils;

public static class PdfPage
{
    public static ViewAsPdf Create(string view, object model, string fileName, IWebHostEnvironment environment, bool hasFooter = true)
    => new(view, model)
    {
        FileName = fileName,
        PageSize = Rotativa.AspNetCore.Options.Size.A4,
        PageMargins = new Rotativa.AspNetCore.Options.Margins()
        {
            Top = 34,
            Bottom = 24,
            Left = 5,
            Right = 5
        },
        CustomSwitches = GetSwitches(environment.WebRootPath, hasFooter),
    };

    // As páginas não usam JavaScript, então a espera padrão do wkhtmltopdf por
    // página, cabeçalho e rodapé é dispensada. Ele só lê arquivos de wwwroot.
    private static string GetSwitches(string root, bool hasFooter)
    {
        var header = Path.Combine(root, "report", "header.html");
        var footer = Path.Combine(root, "report", "footer.html");

        var switches = $"--allow \"{root}\" --javascript-delay 0"
            + $" --header-html \"{header}\" --header-spacing 2";

        // O rodapé fala das amostras ensaiadas, então só cabe nos laudos.
        return hasFooter ? switches + $" --footer-html \"{footer}\" --footer-spacing 4" : switches;
    }
}
