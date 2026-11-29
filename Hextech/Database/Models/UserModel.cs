using Microsoft.EntityFrameworkCore;

namespace Hextech.Database.Models;

[PrimaryKey(nameof(Id))]
public class UserModel
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string Password { get; set; }
    public required string Salt { get; set; }
}