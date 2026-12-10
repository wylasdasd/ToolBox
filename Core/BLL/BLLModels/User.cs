using SqlSugar;
using System.ComponentModel.DataAnnotations;
using Tools.Other;

namespace BLL.BLLModels
{
    [SugarIndex("UserName_unique", nameof(User.UserName), OrderByType.Desc, true)]     //唯一索引 (true表示唯一索引 或者叫 唯一约束)
    public class User
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        public long CreateTime { get; set; } = CusDateTime.ToUnixTimeSeconds(DateTime.UtcNow);

        public string UserName { get; set; }

        public string Password { get; set; } = "123456";

        public string Token { get; set; } = "";

        public bool IsAdmin { get; set; }

        [SqlSugar.SugarColumn(IsEnableUpdateVersionValidation = true
            //,IsOnlyIgnoreInsert = true//禁止插入
            //,IsOnlyIgnoreUpdate = true//禁止更新
            )]//标识版本字段
        public long Ver { get; set; } = 0;
    }

    public class UserBS : User, IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(UserName))
                yield return new ValidationResult("用户名不能为空。", [nameof(UserName)]);

            if (string.IsNullOrWhiteSpace(Password))
                yield return new ValidationResult("当前密码不能为空。", [nameof(Password)]);
            else if (Password.Length < 6 || Password.Length > 50)
                yield return new ValidationResult("密码长度至少为6个字符。", [nameof(Password)]);
        }
    }

    public class ChangePasswordModel
    {
        public ChangePasswordModel(string UserName)
        {
            this.UserName = UserName;
        }

        [Required(ErrorMessage = "用户名不能为空。")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "当前密码不能为空。")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "新密码不能为空。")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "密码长度至少为8个字符。")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "请确认新密码。")]
        [Compare(nameof(NewPassword), ErrorMessage = "两次输入的新密码不一致。")]
        public string ConfirmNewPassword { get; set; }
    }
}