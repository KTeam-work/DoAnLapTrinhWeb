using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            using (var db = new QUANLYBANTRASUAEntities())
            {
                ViewBag.FeaturedProductIds = OrderRules.ProductIdsWithRecipes(db,
                    new[] { "PRD01", "PRD02", "PRD07", "PRD12" });
            }

            return View();
        }

    }
}