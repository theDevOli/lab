using Laboratoire.Domain.Entity;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace Laboratoire.UI.Utils;

/// <summary>
/// Chooses the page of a report type: its own file in Views/Report, when there is one, or the default layout.
/// </summary>
public sealed class ReportLayout(ICompositeViewEngine viewEngine)
{
    private const string Folder = "/Views/Report/";
    private const string Default = $"{Folder}Report.cshtml";

    public static string FileFor(string? labelName)
    => $"Report_{Catalog.GetLayoutName(labelName)}.cshtml";

    public bool HasOwn(string? labelName)
    => viewEngine.GetView(null, Folder + FileFor(labelName), isMainPage: true).Success;

    public string For(string? labelName)
    => HasOwn(labelName) ? Folder + FileFor(labelName) : Default;
}
