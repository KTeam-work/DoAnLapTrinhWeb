using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new DoAnLapTrinhWeb.Services.MvcRequestAccess { Order = 0 });
        }
    }
}
