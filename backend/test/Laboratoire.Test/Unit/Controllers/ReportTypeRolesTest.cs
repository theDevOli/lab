using System.Reflection;
using Laboratoire.UI.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Laboratoire.Test.Unit.Controllers;

public class ReportTypeRolesTest
{
    [Theory]
    [InlineData(typeof(AnalysisTypeController))]
    [InlineData(typeof(CatalogController))]
    [InlineData(typeof(ParameterController))]
    public void OnlyAdminAndChemist_ShouldChangeReportTypes(Type controller)
    {
        var writers = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttributes<HttpMethodAttribute>()
                .Any(attribute => !attribute.HttpMethods.Contains("GET")))
            .ToArray();

        Assert.Equal(2, writers.Length);
        Assert.All(writers, method =>
            Assert.Equal("admin,químico", method.GetCustomAttribute<AuthorizeAttribute>()?.Roles));
    }
}
