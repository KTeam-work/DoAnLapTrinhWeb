using System.Linq;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    public static class MembershipRules
    {
        public static string GetRank(int points, decimal completedOrderSpend)
        {
            if (points >= 1000 || completedOrderSpend >= 10000000m) return "VIP";
            if (points >= 500 || completedOrderSpend >= 5000000m) return "Gold";
            return "Standard";
        }

        internal static decimal GetCompletedOrderSpend(QUANLYBANTRASUAEntities db, string customerId) =>
            db.Orders.Where(o => o.customer_id == customerId && o.status == "Completed")
                .Sum(o => (decimal?)o.total_amount) ?? 0m;

        internal static string GetRank(QUANLYBANTRASUAEntities db, Customer customer) =>
            customer == null ? "Standard" : GetRank(customer.loyalty_point, GetCompletedOrderSpend(db, customer.customer_id));

        internal static string GetAccountRank(QUANLYBANTRASUAEntities db, string userId) =>
            string.IsNullOrWhiteSpace(userId) ? "Standard" :
                GetRank(db, db.Customers.AsNoTracking().SingleOrDefault(c => c.user_id == userId));

        internal static bool IsValidMinimumRank(string rank) =>
            rank == "Standard" || rank == "Gold" || rank == "VIP";

        internal static bool MeetsMinimumRank(string rank, string minimumRank)
        {
            if (minimumRank == "Standard") return true;
            if (minimumRank == "Gold") return rank == "Gold" || rank == "VIP";
            return minimumRank == "VIP" && rank == "VIP";
        }

        public static string VoucherAudience(string minimumRank)
        {
            if (minimumRank == "VIP") return "Chỉ VIP";
            return minimumRank == "Gold" ? "Gold trở lên" : "Tất cả";
        }
    }
}
