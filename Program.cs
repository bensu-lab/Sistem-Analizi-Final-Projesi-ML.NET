using AracBakimTahmin.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
// ML.NET servisini Singleton olarak ekliyoruz; model bir kez eğitilir ve tüm isteklerde hızlıca kullanılır.
builder.Services.AddSingleton<BakimTahminServisi>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();

app.Run();