using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using MoralCompass.Models;
using Npgsql;

namespace MoralCompass.Controllers.Auth;

public class RegistrationController: Controller
{
    private readonly string _connectionString;

    
    public RegistrationController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection");
    }
    
    public IActionResult Registration() => View("~/Views/Auth/Registration.cshtml");

    [HttpPost]
    public IActionResult Registration(Users model)
    {
        var form = Request.Form;
        Console.WriteLine("=== ВСЕ ДАННЫЕ ИЗ ФОРМЫ ===");
        foreach (var key in form.Keys)
        {
            Console.WriteLine($"{key} = {form[key]}");
        }

        Console.WriteLine($"=== МОДЕЛЬ ===");
        Console.WriteLine($"Email: '{model.Email}'");
        Console.WriteLine($"Login: '{model.Login}'");
        Console.WriteLine($"Password: '{model.Password}'");
        
        if (!ModelState.IsValid)
            return View("~/Views/Auth/Registration.cshtml", model);

        if (IsEmailOrLoginExists(model.Email, model.Login))
        {
            ModelState.AddModelError("", "Пользователь с таким email или логином уже существует");
            return View("~/Views/Auth/Registration.cshtml", model);
        }
        
        var password = HashPassword(model.Password);
        
        SaveUser(model.Email, model.Login, password);
        return RedirectToAction("Registration");
    }

    private void SaveUser(string email, string login, string password)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        
        using var cmd = new NpgsqlCommand("INSERT INTO users (email, login, password) VALUES (@email, @login, @password)", conn);
        cmd.Parameters.AddWithValue("email", email);
        cmd.Parameters.AddWithValue("login", login);
        cmd.Parameters.AddWithValue("password", password);
        
        cmd.ExecuteNonQuery();
    }
    
    private bool IsEmailOrLoginExists(string email, string login)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        
        using var cmd = new NpgsqlCommand("SELECT 1 FROM users WHERE email = @email OR login = @login", conn);
        cmd.Parameters.AddWithValue("email", email);
        cmd.Parameters.AddWithValue("login", login);
        
        return cmd.ExecuteReader().HasRows;
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        
        return Convert.ToBase64String(hashedBytes);
    }
}