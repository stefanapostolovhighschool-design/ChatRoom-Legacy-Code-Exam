using System.Collections.Generic;
using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ChatRoom.Tests.Stubs
{
    public static class ControllerTestHelper
    {
        /// <summary>Gives the controller a signed-in user (or an anonymous one when userId is null) and TempData.</summary>
        public static T WithUser<T>(this T controller, string userId)
            where T : Controller
        {
            ClaimsIdentity identity = userId == null
                ? new ClaimsIdentity()
                : new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test");

            DefaultHttpContext httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, new InMemoryTempDataProvider());

            return controller;
        }

        private class InMemoryTempDataProvider : ITempDataProvider
        {
            private IDictionary<string, object> values = new Dictionary<string, object>();

            public IDictionary<string, object> LoadTempData(HttpContext context) => this.values;

            public void SaveTempData(HttpContext context, IDictionary<string, object> values)
                => this.values = values;
        }
    }
}
