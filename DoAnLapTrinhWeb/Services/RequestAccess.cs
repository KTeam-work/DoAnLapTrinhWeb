using DoAnLapTrinhWeb.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Routing;

namespace DoAnLapTrinhWeb.Services
{
    internal static class RequestAccess
    {
        internal static string UserId(HttpSessionStateBase session) => (session?["UserId"] as string)?.Trim();
        internal static string Role(HttpSessionStateBase session) => (session?["UserRole"] as string)?.Trim();
        internal static bool IsAdmin(HttpSessionStateBase session) => Role(session) == "R01";
        internal static bool IsStaff(HttpSessionStateBase session) => IsAdmin(session) || Role(session) == "R02";

        internal static bool IsActive(HttpSessionStateBase session)
        {
            var userId = UserId(session);
            if (string.IsNullOrEmpty(userId)) return false;

            using (var db = new QUANLYBANTRASUAEntities())
            {
                var user = db.Users.Where(u => u.user_id == userId && u.status == "Active")
                    .Select(u => new { u.role_id, u.password }).FirstOrDefault();
                var role = user?.role_id?.Trim();
                if ((role == "R01" || role == "R02" || role == "R03") &&
                    string.Equals(session["PasswordStamp"] as string, AccountPasswords.Fingerprint(user.password), StringComparison.Ordinal))
                {
                    session["UserRole"] = role;
                    return true;
                }
            }

            session.Clear();
            return false;
        }

        internal static bool IsRead(HttpRequestBase request) =>
            request.HttpMethod == "GET" || request.HttpMethod == "HEAD" || request.HttpMethod == "OPTIONS";

        internal static bool IsSameOriginWrite(HttpRequestBase request)
        {
            var token = request.Headers["X-RequestVerificationToken"];
            if (string.IsNullOrEmpty(token) && request.HttpMethod == "POST" &&
                (request.ContentType ?? "").StartsWith("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
                token = request.Unvalidated.Form["__RequestVerificationToken"];
            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    AntiForgery.Validate(request.Cookies[AntiForgeryConfig.CookieName]?.Value, token);
                    return true;
                }
                catch (HttpAntiForgeryException) { return false; }
            }

            var reference = request.Headers["Origin"] ?? request.Headers["Referer"];
            return Uri.TryCreate(reference, UriKind.Absolute, out var origin)
                && string.Equals(origin.Scheme, request.Url.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(origin.IdnHost, request.Url.IdnHost, StringComparison.OrdinalIgnoreCase)
                && origin.Port == request.Url.Port;
        }
    }

    public sealed class MvcRequestAccess : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext context)
        {
            var http = context.HttpContext;
            var request = http.Request;
            var controller = context.ActionDescriptor.ControllerDescriptor.ControllerName;
            var action = context.ActionDescriptor.ActionName;
            var role = RequiredRole(controller, action);

            if (role != null && !RequestAccess.IsActive(http.Session))
            {
                context.Result = RequestAccess.IsRead(request) && !request.IsAjaxRequest() &&
                    !((request.AppRelativeCurrentExecutionFilePath ?? "").StartsWith("~/api/", StringComparison.OrdinalIgnoreCase))
                    ? (ActionResult)new RedirectToRouteResult(new RouteValueDictionary(new
                    {
                        controller = "Account", action = "Login", returnUrl = request.RawUrl
                    }))
                    : new HttpStatusCodeResult(401);
                return;
            }

            if ((role == "admin" && !RequestAccess.IsAdmin(http.Session)) ||
                (role == "staff" && !RequestAccess.IsStaff(http.Session)))
            {
                context.Result = new HttpStatusCodeResult(403);
                return;
            }

            if (!RequestAccess.IsRead(request) && !RequestAccess.IsSameOriginWrite(request))
                context.Result = new HttpStatusCodeResult(403);
        }

        private static string RequiredRole(string controller, string action)
        {
            action = action.ToUpperInvariant();
            switch (controller.ToUpperInvariant())
            {
                case "DASHBOARD":
                case "EMPLOYEE":
                case "CATEGORY":
                case "SIZE":
                case "TOPPING":
                case "RECIPE":
                case "VOUCHER":
                    return "admin";
                case "REVIEW":
                    return action == "PRODUCT" ? null : "admin";
                case "PRODUCT":
                    return action == "SUBMITREVIEW" || action == "EDITREVIEW" ? "user" : action == "DETAILS" ? null : "admin";
                case "CUSTOMER":
                    return action == "INDEX" || action == "DETAILS" || action == "ADDCUSTOMER" ||
                        action == "UPDATEPROFILE" || action == "SENDACCOUNTINVITATION" ? "staff" : "admin";
                case "SHIFT":
                    return action == "ASSIGNSHIFT" || action == "DELETESHIFT" || action == "CHANGESHIFT" || action == "PUBLISHWEEK"
                        ? "admin" : "staff";
                case "INGREDIENT":
                case "INVENTORY":
                    return "staff";
                case "ORDER":
                    return action == "INDEX" || action == "POS" || action == "POSAVAILABILITY" || action == "CREATEPOSORDER" || action == "GETCUSTOMERINFO"
                        ? "staff" : "user";
                case "ORDERAPI":
                    return action == "UPDATESTATUS" ? "staff" : "user";
                case "PAYMENT":
                    return action == "VNPAYRETURN" || action == "VNPAYIPN" ? null : "user";
                case "PROFILE":
                    return "user";
                case "MENU":
                    return action == "INDEX" || action == "GETPRODUCTDETAILS" ? null : "user";
                case "NOTIFICATION":
                    return action == "GETNOTIFICATIONS" ? null : "user";
                default:
                    return null;
            }
        }
    }

    public sealed class ApiRequestAccess : System.Web.Http.Filters.AuthorizationFilterAttribute
    {
        public override void OnAuthorization(System.Web.Http.Controllers.HttpActionContext actionContext)
        {
            var http = new HttpContextWrapper(HttpContext.Current);
            if (RequestAccess.IsRead(http.Request)) return;

            if (!RequestAccess.IsActive(http.Session))
                actionContext.Response = new HttpResponseMessage(HttpStatusCode.Unauthorized);
            else if (!RequestAccess.IsAdmin(http.Session) || !RequestAccess.IsSameOriginWrite(http.Request))
                actionContext.Response = new HttpResponseMessage(HttpStatusCode.Forbidden);
        }
    }
}
