using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography.Pkcs;

namespace RepairTireSystem.Models
{
    public class Dbconnect : DbContext
    {
        public Dbconnect(DbContextOptions<Dbconnect> options): base(options) { }
    }
}
