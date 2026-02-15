using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using System.Text;

namespace FreshFarmMarket.Services
{
    public class DataProtectionService
    {
        // This is the tool that handles the actual encryption
        private readonly IDataProtector _protector;

        // Constructor: We ask ASP.NET for a "Provider" to create our protector
        public DataProtectionService(IDataProtectionProvider provider)
        {
            // "FreshFarmMarket.Auth.v1" is our unique "Secret Key" purpose string.
            _protector = provider.CreateProtector("FreshFarmMarket.Auth.v1");
        }

        // FEATURE 1: ENCRYPTION (For Credit Card)
        public string Encrypt(string input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            return _protector.Protect(input);
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return null;
            return _protector.Unprotect(cipherText);
        }
    }
}