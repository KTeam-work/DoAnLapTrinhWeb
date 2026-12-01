using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;

namespace DoAnLapTrinhWeb.App_Start
{
    public class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            config.Filters.Add(new DoAnLapTrinhWeb.Services.ApiRequestAccess());
            // Bật định tuyến Attribute Routing cho API Controller ([RoutePrefix], [Route])
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional },
                constraints: new { controller = @"(?!(?:orders|vouchers)$).+" }
            );
        }
    }
}
