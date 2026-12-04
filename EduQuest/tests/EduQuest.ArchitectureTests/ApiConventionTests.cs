using System.Reflection;
using EduQuest.Api.Controllers;
using EduQuest.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.ArchitectureTests;

/// <summary>Security by default on the HTTP surface.</summary>
public sealed class ApiConventionTests
{
    private static readonly Type[] Controllers = typeof(ApiControllerBase).Assembly.GetTypes()
        .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
        .ToArray();

    [Fact]
    public void Every_controller_is_authenticated_by_default()
    {
        Assert.NotEmpty(Controllers);
        foreach (var controller in Controllers)
            Assert.True(controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any(),
                $"{controller.Name} must require authentication (inherit ApiControllerBase)");
    }

    [Fact]
    public void Anonymous_endpoints_are_only_sign_up_and_sign_in()
    {
        var anonymous = Controllers
            .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null || c.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToList();
        Assert.All(anonymous, name => Assert.StartsWith("AuthController.", name));
    }

    [Theory]
    [InlineData("ClassroomsController", AppRoles.TeacherPolicy)]
    [InlineData("QuestionBankController", AppRoles.AdminPolicy)]
    public void Role_areas_are_protected_by_a_policy(string controllerName, string policy)
    {
        var controller = Controllers.Single(c => c.Name == controllerName);
        Assert.Contains(controller.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == policy);
    }

    [Fact]
    public void Controllers_stay_thin_and_never_touch_the_database()
    {
        foreach (var controller in Controllers)
        {
            var dependencies = controller.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType);
            Assert.DoesNotContain(dependencies, t => t.Namespace?.StartsWith("EduQuest.Infrastructure", StringComparison.Ordinal) == true);
        }
    }
}
