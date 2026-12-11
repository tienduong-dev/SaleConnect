using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SaleConnect.Infrastructure;
using SaleConnect.Infrastructure.Data;
using SaleConnect.PublicApi.Auth;
using SaleConnect.PublicApi.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ===== Dùng chung Core + Infrastructure với bản web =====
builder.Services.AddInfrastructure(builder.Configuration);

// ===== Xác thực bằng JWT =====
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
          ?? throw new InvalidOperationException("Thiếu cấu hình 'Jwt' trong appsettings.json.");
if (jwt.Key.Length < 32) throw new InvalidOperationException("Jwt:Key phải có ít nhất 32 ký tự.");
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

// AddIdentity (trong AddInfrastructure) đặt cookie làm mặc định; API ghi đè sang JWT Bearer
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IApiCurrentUser, ApiCurrentUser>();

builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); // enum dạng chữ: "Negotiation"

// ===== Swagger: tài liệu API + nút Authorize để dán token =====
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaleConnect API",
        Version = "v1",
        Description = "API của hệ thống CRM SaleConnect. Gọi POST /api/auth/login để lấy token, rồi bấm Authorize."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Dán access token (không cần gõ chữ Bearer)."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });

    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

var app = builder.Build();

// CSDL và dữ liệu mẫu do SaleConnect.Web tạo. API chỉ kiểm tra kết nối, tránh hai ứng dụng
// cùng tạo CSDL một lúc khi chạy song song.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (!await db.Database.CanConnectAsync())
        throw new InvalidOperationException(
            "Chưa có CSDL SaleConnectDb. Hãy chạy SaleConnect.Web một lần để tạo CSDL và dữ liệu mẫu.");
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.DocumentTitle = "SaleConnect API");
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
