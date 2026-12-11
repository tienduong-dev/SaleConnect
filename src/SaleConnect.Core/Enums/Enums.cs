using System.ComponentModel.DataAnnotations;

namespace SaleConnect.Core.Enums;

public enum LeadStatus
{
    [Display(Name = "Mới")] New = 0,
    [Display(Name = "Đã liên hệ")] Contacted = 1,
    [Display(Name = "Tiềm năng cao")] Qualified = 2,
    [Display(Name = "Không phù hợp")] Unqualified = 3,
    [Display(Name = "Đã chuyển thành khách hàng")] Converted = 4
}

public enum LeadSource
{
    [Display(Name = "Website")] Website = 0,
    [Display(Name = "Facebook")] Facebook = 1,
    [Display(Name = "Được giới thiệu")] Referral = 2,
    [Display(Name = "Sự kiện / Hội thảo")] Event = 3,
    [Display(Name = "Gọi điện chủ động")] ColdCall = 4,
    [Display(Name = "Khác")] Other = 5
}

public enum CustomerType
{
    [Display(Name = "Doanh nghiệp")] Company = 0,
    [Display(Name = "Cá nhân")] Individual = 1
}

public enum DealStage
{
    [Display(Name = "Tiếp cận")] Prospecting = 0,
    [Display(Name = "Đánh giá nhu cầu")] Qualification = 1,
    [Display(Name = "Gửi báo giá")] Proposal = 2,
    [Display(Name = "Thương lượng")] Negotiation = 3,
    [Display(Name = "Thành công")] Won = 4,
    [Display(Name = "Thất bại")] Lost = 5
}

public enum ActivityType
{
    [Display(Name = "Gọi điện")] Call = 0,
    [Display(Name = "Email")] Email = 1,
    [Display(Name = "Gặp mặt")] Meeting = 2,
    [Display(Name = "Ghi chú")] Note = 3,
    [Display(Name = "Công việc")] Task = 4
}

public enum QuoteStatus
{
    [Display(Name = "Nháp")] Draft = 0,
    [Display(Name = "Đã gửi khách")] Sent = 1,
    [Display(Name = "Khách đồng ý")] Accepted = 2,
    [Display(Name = "Khách từ chối")] Rejected = 3
}
