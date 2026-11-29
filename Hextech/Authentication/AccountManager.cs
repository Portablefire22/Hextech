using System.Security.Cryptography;
using System.Text;
using Hextech.Authentication.Events;
using Hextech.Authentication.Methods;
using Hextech.Database;
using Hextech.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Hextech.Authentication;

public static class AccountManager
{

    public static int Iterations { get; } = 4096;
   
    
    public static bool RegisterUser(RegisterArgs args)
    {
        var db = new HextechContext();

        if (db.Users.SingleOrDefault(x =>
                x.Username.ToLower() == args.Username.ToLower()
            ) != null) return false;
        // Username should be unique at this point

        var random = new Random();
        var saltBytes =  new byte[32];
        random.NextBytes(saltBytes);
        var salt = Convert.ToBase64String(saltBytes);
        var password = ScramShaAuthenticationDetails.Normalise(args.Password);
        if (password == null) return false;
        var saltedPassword = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), saltBytes, Iterations, HashAlgorithmName.SHA256, 32);
        var result = Convert.ToBase64String(saltedPassword);
        var user = new UserModel()
        {
            Username = args.Username,
            Salt = salt,
            Password = result,
        };

        db.Users.Add(user);
        db.SaveChanges();
        return true;
    }

    public static UserModel? GetUser(string username)
    {
        var db = new HextechContext();
        var user = db.Users.SingleOrDefault(x => x.Username.ToLower() ==  username.ToLower());
        return user;
    }

    
}