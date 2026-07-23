using enterpriseCore.Api.Common;
using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Entity;
using enterpriseCore.Api.Model.Enum;
using enterpriseCore.Api.Model.ServerUsedDto;
using enterpriseCore.Api.Repository.Interfaces;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace enterpriseCore.Api.Authorization.Jwt
{
    /// <summary>
    /// We add JWT Validation and Generation
    /// We need to implement Reference Token also and used this refernce token For Validated token and regenerated Access token
    /// </summary>
    public class JwtUtils : IJwtUtils
    {
        private readonly IConfiguration _configuration;
        private readonly IRefreshTokenRepository _refreshTokenRepository;

        public JwtUtils(IConfiguration configuration, IRefreshTokenRepository refreshTokenRepository)
        {
            this._configuration = configuration;
            this._refreshTokenRepository = refreshTokenRepository;
        }

        // need to
        public TokenDto GeneratedJwtToken(Users user)
        {
            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim("Role", user.Role.ToString())
            };

            // token genearted - issuer: who issue, audience: for what web , app or for allss
            var tokenHandler = new JwtSecurityToken(
                issuer: this._configuration[Constants.Jwt.Secret],
                audience: this._configuration[Constants.Jwt.Audience],
                expires: DateTime.UtcNow.AddMinutes(double.Parse(this._configuration[Constants.Jwt.AccessTokenTtl] ?? "15")),
                claims: authClaims
                );

            return new TokenDto
            {
                //Converde into Jwt string
                Token = new JwtSecurityTokenHandler().WriteToken(tokenHandler),
                ValidTo = tokenHandler.ValidTo,
            };
        }

        public AuthUserDto? ValidateJwtToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var secret = this._configuration[Constants.Jwt.Secret];
            if (string.IsNullOrEmpty(secret))
                return null;

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(secret);
            try
            {
                // Jwt token validation method
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    // set clockskew to zero so tokens expire exactly at token expiration time (instead of 5 minutes later)
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                var authUser = new AuthUserDto();

                // Add token value in AuthUserDto
                authUser.UserId = jwtToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
                var roleClaim = jwtToken.Claims.FirstOrDefault(x => x.Type == "role")?.Value;
                if (!string.IsNullOrEmpty(roleClaim) && Enum.TryParse<UserRole>(roleClaim, out UserRole role))
                {
                    authUser.Role = role;
                }
                else
                {
                    authUser.Role = UserRole.User;
                }
                // Need to add Role in token clame also 
                return authUser;
            }
            catch (Exception ex)
            {
                //try to add logs
                return null;
            }

        }

        public string GenerateInviteToken(string email)
        {
            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim("TokenType", "Invite")
            };

            var secret = this._configuration[Constants.Jwt.InviteSecret];
            var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(authClaims),
                Expires = DateTime.UtcNow.AddMinutes(double.Parse(this._configuration[Constants.Jwt.InviteTokenTtl] ?? "1440")),
                SigningCredentials = creds,
                Issuer = this._configuration[Constants.Jwt.Issuer],
                Audience = this._configuration[Constants.Jwt.Audience]
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }

        public AuthUserDto? ValidateInviteToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var secret = this._configuration[Constants.Jwt.InviteSecret];
            if (string.IsNullOrEmpty(secret))
                return null;

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(secret);
            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                var authUser = new AuthUserDto();

                authUser.UserId = jwtToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value ?? string.Empty;

                return authUser;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<RefreshToken> GenerateRefreshTokenAsync(string ipaddress, Users user, DateTime? expires = null, CancellationToken cancellationToken = default)
        {
            RefreshToken refreshToken = null!;
            bool isUnique = false;

            do
            {
                var tokenString = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));
                var existing = await _refreshTokenRepository.GetByTokenAsync(new LoggingProperties(), tokenString, cancellationToken);
                if (existing == null)
                {
                    refreshToken = new RefreshToken
                    {
                        Token = tokenString,
                        Expires = expires ?? DateTime.UtcNow.AddDays(double.Parse(this._configuration[Constants.Jwt.RefreshTokenTtl] ?? "30")),
                        CreatedOn = DateTime.UtcNow,
                        UserId = user.Id,
                        IpAddress = ipaddress,
                    };
                    isUnique = true;
                }
            } while (!isUnique);

            return refreshToken;
        }

    }

}