// using YTMT_GIFT.Component;
using YTMT_GIFT.Models;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using RepairTireSystem.Models;

var builder = WebApplication.CreateBuilder(args);

string? connectionString = builder.Configuration.GetConnectionString("dbConnect");

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromSeconds(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpClient("CloudApi", c =>
{
    c.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddDbContext<Dbconnect>(options => {
    //options.UseSqlServer(connectionString,
    options.UseSqlServer(connectionString,

        sqlServerOptionsAction: sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5, // ลองใหม่ได้สูงสุด 5 ครั้ง
                maxRetryDelay: TimeSpan.FromSeconds(30), // หน่วงเวลาสูงสุด 10 วินาทีต่อครั้ง
                errorNumbersToAdd: null);
            sqlOptions.CommandTimeout(60); // กำหนดเวลา timeout เป็น 60 วินาที
            sqlOptions.EnableRetryOnFailure();
        }
    );
});

builder.Services.AddDbContext<ProductModel>(options =>
        options.UseSqlServer(connectionString));



builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
});


var keysFolder = new DirectoryInfo(@".\keys");
if (!keysFolder.Exists) keysFolder.Create();

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(keysFolder) // กำหนดที่เก็บคีย์การเข้ารหัส
    .SetApplicationName("YTMT_GIFT")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));


    var app = builder.Build();
    app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles(
        new StaticFileOptions
        {
            ServeUnknownFileTypes = true,
            DefaultContentType = "application/octet-stream"
        });

app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Login}/{id?}");

app.Run();
