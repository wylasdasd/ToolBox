using BLL.BLLModels;
using BLL.UserBLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SqlSugar;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Tools.Framework.Exceptions;

namespace WebBlazor.Controllers
{
    public class UserController : ApiControllerBase
    {
        private UserInDB UserBLL;
        private InitDB InitDB;
        private readonly IConfiguration _configuration;

        public UserController(SqlSugarClient SqlSugarClientDb, IConfiguration configuration)
        {
            UserBLL = new UserInDB(SqlSugarClientDb);
            InitDB = new InitDB(SqlSugarClientDb);
            _configuration = configuration;
        }

        [HttpPost("/api/user/update_passdata")]
        public async Task<ActionResult> UpdateUser([FromBody] ChangePasswordModel changePasswordModel)
        {
            var res = await UserBLL.UpdatePassWordData(new User { Password = changePasswordModel.CurrentPassword, UserName = changePasswordModel.UserName }, changePasswordModel.NewPassword);
            if (res > 0)
            {
                var user = UserBLL.GetUser(new User { Password = changePasswordModel.NewPassword, UserName = changePasswordModel.UserName });
                if (user == null)
                    return BadRequest();

                user.Token = GetToken(user);
                await UserBLL.UpdateAsync(user);
                return Ok(user);
            }
            return BadRequest();
        }

        [HttpPost("/api/user/login")]
        public async Task<ActionResult<User>> Login([FromBody] UserBS user)
        {
            if (user == null || string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Password))
                return BadRequest();

            User res;
            try
            {
                res = UserBLL.GetUser(new User { Password = user.Password, UserName = user.UserName });
            }
            catch (DBException)
            {
                return NotFound();
            }

            if (res == null)
                return NotFound();

            res.Token = GetToken(res);
            await UserBLL.UpdateAsync(res);
            // 6. 返回 Token
            return Ok(res.Token);
        }

        [Authorize] // 确保只有认证用户才能登出
        [HttpPost("/api/user/logout")]
        public async Task<IActionResult> Logout()
        {
            // 从请求头中获取当前使用的 JWT Token
            var accessToken = HttpContext.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

            if (string.IsNullOrEmpty(accessToken))
            {
                return BadRequest("未在请求头中找到访问令牌。");
            }

            // 解析 Token 以获取其剩余有效期
            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken jwtToken;
            try
            {
                jwtToken = handler.ReadJwtToken(accessToken);
            }
            catch (Exception)
            {
                return BadRequest("无效的访问令牌。"); // Token 格式不正确
            }

            var expirationTime = jwtToken.ValidTo;
            // 计算 Token 剩余的有效时间
            var remainingLifetime = expirationTime - DateTime.UtcNow;

            if (remainingLifetime.TotalSeconds > 0)
            {
                // 将 Token 加入黑名单，有效期与 Token 剩余有效期相同
                // 需要存储，然后中间件识别认证
            }

            return Ok("登出成功。");
        }

        [HttpGet("/api/user/createtable_1269871902")]
        public async Task<ActionResult> CreateTable()
        {
            InitDB.InitTable();
            if (UserBLL.GetUser(new BLL.BLLModels.User { UserName = "wyl", IsAdmin = true }) == null)
                ///创建管理员
                await UserBLL.InsertData(new BLL.BLLModels.User { UserName = "wyl", IsAdmin = true });
            return Ok();
        }

        private string GetToken(User user)
        {
            ArgumentNullException.ThrowIfNull(user);
            ArgumentException.ThrowIfNullOrEmpty(user.UserName);

            // 2. 创建 Claims（声明），包含用户身份信息和角色
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName), // Subject (主题)
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // JWT ID
                new Claim(ClaimTypes.NameIdentifier, user.UserName), // 用户名
                new Claim(ClaimTypes.Role, user.IsAdmin?"Admin":"User") // 示例角色
            };

            // 3. 从配置中获取密钥和发行人、受众
            var jwtSettings = _configuration.GetSection("Jwt");
            var secretKey = jwtSettings["Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];

            // 4. 创建安全密钥
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            // 5. 创建 JWT Token
            var expireMinutes = jwtSettings.GetValue("ExpireMinutes", 30);
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                signingCredentials: credentials);

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenString = tokenHandler.WriteToken(token);
            return tokenString;
        }
    }
}