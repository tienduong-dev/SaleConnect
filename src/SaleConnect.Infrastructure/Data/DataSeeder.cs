using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Constants;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Infrastructure.Identity;

namespace SaleConnect.Infrastructure.Data;

/// <summary>Tạo CSDL (nếu chưa có), vai trò, tài khoản demo và dữ liệu mẫu tiếng Việt.</summary>
public static class DataSeeder
{
    public const string DemoPassword = "Pass@123";

    public static async Task SeedAsync(AppDbContext db, UserManager<ApplicationUser> userManager,
                                       RoleManager<IdentityRole> roleManager)
    {
        // Có migration thì chạy migration, chưa có thì tạo thẳng CSDL từ model
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { Roles.Admin, Roles.Manager, Roles.Sales })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var admin = await EnsureUserAsync(userManager, "admin@saleconnect.vn", "Quản Trị Viên", Roles.Admin);
        var manager = await EnsureUserAsync(userManager, "quanly@saleconnect.vn", "Lê Minh Quân", Roles.Manager);
        var an = await EnsureUserAsync(userManager, "an.nguyen@saleconnect.vn", "Nguyễn Văn An", Roles.Sales);
        var binh = await EnsureUserAsync(userManager, "binh.tran@saleconnect.vn", "Trần Thị Bình", Roles.Sales);

        if (await db.Leads.AnyAsync() || await db.Customers.AnyAsync()) return;

        var now = DateTime.Now;

        // ===== Lead =====
        var leads = new List<(Lead lead, int daysAgo, LeadStatus status)>
        {
            (new Lead("Phạm Quốc Huy", "Công ty TNHH Huy Phát", "huy@huyphat.vn", "0912345678", LeadSource.Website, "Quan tâm gói CRM cho 20 nhân viên", an.Id), 2, LeadStatus.New),
            (new Lead("Đỗ Thu Hà", "Nhà sách Thu Hà", "ha.do@gmail.com", "0987654321", LeadSource.Facebook, null, an.Id), 4, LeadStatus.Contacted),
            (new Lead("Vũ Đức Thắng", "Cơ khí Thắng Lợi", null, "0905111222", LeadSource.Referral, "Anh Quân giới thiệu", binh.Id), 6, LeadStatus.Qualified),
            (new Lead("Hoàng Mai Anh", null, "maianh.hoang@gmail.com", "0938222333", LeadSource.Event, "Gặp tại hội thảo chuyển đổi số", binh.Id), 9, LeadStatus.Contacted),
            (new Lead("Ngô Thanh Tùng", "Logistics Tùng Phong", "tung@tungphong.com", "0977333444", LeadSource.ColdCall, null, an.Id), 12, LeadStatus.Unqualified),
            (new Lead("Bùi Thị Lan", "Spa Lan Chi", "lanchi.spa@gmail.com", "0966444555", LeadSource.Facebook, "Muốn quản lý khách quen", binh.Id), 1, LeadStatus.New),
            (new Lead("Đặng Văn Khoa", "Nội thất Khoa Gia", "khoa@khoagia.vn", "0918555666", LeadSource.Website, null, null), 0, LeadStatus.New),
            (new Lead("Trịnh Ngọc Minh", "Phòng khám Minh Tâm", "minhtam.clinic@gmail.com", "0903666777", LeadSource.Referral, null, an.Id), 15, LeadStatus.Qualified),
            (new Lead("Lý Hải Yến", null, null, "0945777888", LeadSource.Other, "Hỏi giá qua hotline", null), 3, LeadStatus.New),
            (new Lead("Mai Xuân Trường", "Xây dựng Trường Sơn", "truong@truongson.vn", "0913888999", LeadSource.Event, null, binh.Id), 20, LeadStatus.Contacted),
        };
        foreach (var (lead, daysAgo, status) in leads)
        {
            if (status != LeadStatus.New) lead.ChangeStatus(status);
            db.Leads.Add(lead);
            SetCreatedAt(db, lead, now.AddDays(-daysAgo));
        }

        // ===== Khách hàng + người liên hệ + cơ hội =====
        Customer NewCustomer(string name, CustomerType type, string? tax, string email, string phone,
                             string address, string industry, string owner, int daysAgo)
        {
            var c = new Customer(name, type, tax, email, phone, address, industry, owner);
            db.Customers.Add(c);
            SetCreatedAt(db, c, now.AddDays(-daysAgo));
            return c;
        }

        var minhPhat = NewCustomer("Công ty CP Thương mại Minh Phát", CustomerType.Company, "0101234567", "lienhe@minhphat.vn", "02437771234", "12 Trần Duy Hưng, Cầu Giấy, Hà Nội", "Bán lẻ", an.Id, 90);
        minhPhat.AddContact("Nguyễn Thị Hồng", "Trưởng phòng mua hàng", "hong@minhphat.vn", "0912000111", true);
        minhPhat.AddContact("Trần Văn Nam", "Kế toán", "nam.kt@minhphat.vn", "0912000222", false);

        var anPhu = NewCustomer("Công ty TNHH Công nghệ An Phú", CustomerType.Company, "0109876543", "info@anphu.tech", "02462881234", "88 Láng Hạ, Đống Đa, Hà Nội", "Công nghệ thông tin", an.Id, 60);
        anPhu.AddContact("Lê Hoàng Phúc", "Giám đốc", "phuc@anphu.tech", "0988000333", true);

        var greenFood = NewCustomer("Chuỗi cửa hàng GreenFood", CustomerType.Company, "0315552222", "cskh@greenfood.vn", "02838224455", "45 Nguyễn Trãi, Quận 1, TP.HCM", "Thực phẩm", binh.Id, 45);
        greenFood.AddContact("Phan Thị Ngọc", "Quản lý vận hành", "ngoc@greenfood.vn", "0909000444", true);

        var hoaBinh = NewCustomer("Khách sạn Hoà Bình", CustomerType.Company, "0107778888", "booking@hoabinhhotel.vn", "02439335566", "27 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội", "Du lịch - Khách sạn", binh.Id, 30);
        hoaBinh.AddContact("Đinh Công Sơn", "Phó giám đốc", "son@hoabinhhotel.vn", "0904000555", true);

        var chiLinh = NewCustomer("Nguyễn Thuỳ Linh", CustomerType.Individual, null, "linh.nguyen@gmail.com", "0934000666", "Hà Đông, Hà Nội", "Cá nhân kinh doanh online", an.Id, 20);
        chiLinh.AddContact("Nguyễn Thuỳ Linh", "Chủ shop", "linh.nguyen@gmail.com", "0934000666", true);

        var vietTin = NewCustomer("Công ty CP Giáo dục Việt Tín", CustomerType.Company, "0106665555", "contact@viettin.edu.vn", "02435556677", "102 Hoàng Quốc Việt, Bắc Từ Liêm, Hà Nội", "Giáo dục", binh.Id, 10);
        vietTin.AddContact("Vũ Thị Thảo", "Trưởng phòng tuyển sinh", "thao@viettin.edu.vn", "0915000777", true);

        var deals = new List<(Deal deal, DealStage stage, int closedDaysAgo, string? lostReason)>
        {
            (minhPhat.AddDeal("Triển khai CRM cho 30 nhân viên bán hàng", 180_000_000, now.AddDays(20), an.Id), DealStage.Negotiation, 0, null),
            (minhPhat.AddDeal("Gia hạn bảo trì năm 2027", 36_000_000, now.AddDays(45), an.Id), DealStage.Proposal, 0, null),
            (anPhu.AddDeal("Tích hợp tổng đài với CRM", 75_000_000, now.AddDays(-5), an.Id), DealStage.Won, 5, null),
            (anPhu.AddDeal("Gói đào tạo sử dụng phần mềm", 15_000_000, now.AddDays(10), an.Id), DealStage.Qualification, 0, null),
            (greenFood.AddDeal("Quản lý khách hàng thân thiết cho 12 cửa hàng", 240_000_000, now.AddDays(30), binh.Id), DealStage.Proposal, 0, null),
            (greenFood.AddDeal("Ứng dụng tích điểm trên điện thoại", 120_000_000, now.AddDays(-12), binh.Id), DealStage.Lost, 12, "Khách chọn nhà cung cấp khác có giá thấp hơn"),
            (hoaBinh.AddDeal("CRM chăm sóc khách lưu trú", 95_000_000, now.AddDays(15), binh.Id), DealStage.Prospecting, 0, null),
            (hoaBinh.AddDeal("Email marketing mùa lễ hội", 25_000_000, now.AddDays(-2), binh.Id), DealStage.Won, 2, null),
            (chiLinh.AddDeal("Gói CRM cá nhân 12 tháng", 4_800_000, now.AddDays(7), an.Id), DealStage.Prospecting, 0, null),
            (vietTin.AddDeal("Quản lý học viên tiềm năng", 150_000_000, now.AddDays(25), binh.Id), DealStage.Qualification, 0, null),
        };
        foreach (var (deal, stage, closedDaysAgo, lostReason) in deals)
        {
            if (stage == DealStage.Lost) deal.MarkLost(lostReason!);
            else deal.MoveTo(stage);
            if (deal.IsClosed)
                db.Entry(deal).Property(nameof(Deal.ClosedAt)).CurrentValue = now.AddDays(-closedDaysAgo);
        }

        await db.SaveChangesAsync();

        // ===== Hoạt động chăm sóc =====
        var leadHuy = leads[0].lead;
        db.Activities.AddRange(
            new Activity(ActivityType.Call, "Gọi giới thiệu sản phẩm", "Khách hẹn gửi báo giá chi tiết", null, minhPhat.Id, null, null, an.Id),
            new Activity(ActivityType.Meeting, "Họp chốt hợp đồng với chị Hồng", null, now.AddDays(2).Date.AddHours(9), minhPhat.Id, null, minhPhat.Deals.First().Id, an.Id),
            new Activity(ActivityType.Task, "Gửi báo giá gói bảo trì", null, now.AddDays(-1).Date.AddHours(17), minhPhat.Id, null, minhPhat.Deals.Last().Id, an.Id),
            new Activity(ActivityType.Email, "Gửi tài liệu giới thiệu", null, null, greenFood.Id, null, null, binh.Id),
            new Activity(ActivityType.Meeting, "Demo phần mềm tại cửa hàng Quận 1", null, now.AddDays(4).Date.AddHours(14), greenFood.Id, null, greenFood.Deals.First().Id, binh.Id),
            new Activity(ActivityType.Task, "Khảo sát quy trình lễ tân", null, now.AddDays(1).Date.AddHours(10), hoaBinh.Id, null, null, binh.Id),
            new Activity(ActivityType.Call, "Gọi lần đầu cho anh Huy", "Anh Huy muốn xem demo tuần sau", now.AddDays(3).Date.AddHours(15), null, leadHuy.Id, null, an.Id)
        );
        await db.SaveChangesAsync();

        // ===== Sản phẩm / dịch vụ =====
        var crmBasic = new Product("CRM-BASIC", "SaleConnect gói Cơ bản", "Người dùng/năm", 1_800_000, "Quản lý khách hàng, cơ hội, hoạt động");
        var crmPro = new Product("CRM-PRO", "SaleConnect gói Chuyên nghiệp", "Người dùng/năm", 4_800_000, "Thêm báo giá, báo cáo nâng cao, phân quyền");
        var setup = new Product("DV-TRIENKHAI", "Dịch vụ triển khai và cấu hình", "Gói", 25_000_000, null);
        var training = new Product("DV-DAOTAO", "Đào tạo sử dụng (1 buổi 4 giờ)", "Buổi", 4_000_000, null);
        var import = new Product("DV-NHAPLIEU", "Chuyển dữ liệu từ Excel", "Gói", 8_000_000, null);
        var api = new Product("TICH-HOP-API", "Tích hợp tổng đài / website qua API", "Gói", 30_000_000, null);
        db.Products.AddRange(crmBasic, crmPro, setup, training, import, api);
        await db.SaveChangesAsync();

        // ===== Báo giá mẫu =====
        var year = now.Year;
        var q1 = new Quote($"BG-{year}-0001", deals[0].deal, an.Id); // Minh Phát – đang thương lượng
        q1.AddProduct(crmPro, 30);
        q1.AddProduct(setup, 1);
        q1.AddProduct(training, 2);
        q1.UpdateTerms(now.Date.AddDays(-6), now.Date.AddDays(9), 5, 10, "Giá đã bao gồm hỗ trợ kỹ thuật 12 tháng.");
        q1.MarkSent();

        var q2 = new Quote($"BG-{year}-0002", deals[4].deal, binh.Id); // GreenFood – gửi báo giá
        q2.AddProduct(crmBasic, 60);
        q2.AddProduct(import, 1);
        q2.UpdateTerms(now.Date, now.Date.AddDays(15), 0, 10, null);

        db.Quotes.AddRange(q1, q2);
        await db.SaveChangesAsync();
    }

    private static void SetCreatedAt(AppDbContext db, BaseEntity entity, DateTime value)
        => db.Entry(entity).Property(nameof(BaseEntity.CreatedAt)).CurrentValue = value;

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string email, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, DemoPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
