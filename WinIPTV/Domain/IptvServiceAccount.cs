// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.ComponentModel.DataAnnotations;

namespace WinIPTV.Domain
{
    public enum IptvServiceType
    {
        Xtream = 0,
        M3uPlaylist = 1
    }

    public class IptvServiceAccount : Entity, IEquatable<IptvServiceAccount>
    {
        [Required]
        public string FriendlyName { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        [Required]
        public string ServiceUrl { get; set; } = string.Empty;

        public IptvServiceType ServiceType { get; set; } = IptvServiceType.Xtream;

        public string? EpgSourceUrl { get; set; }

        public int EpgOffsetMinutes { get; set; } = -60;

        public bool IsActive { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? LastAuthenticatedAtUtc { get; set; }

        public DateTime? SubscriptionExpiryDate { get; set; }

        public DateTime? LastLiveRefresh { get; set; }

        public IptvServiceAccount() { }

        public bool Equals(IptvServiceAccount? other)
        {
            if (other == null)
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return
                FriendlyName == other.FriendlyName
                &&
                Username == other.Username
                &&
                Password == other.Password
                &&
                ServiceUrl == other.ServiceUrl
                &&
                ServiceType == other.ServiceType
                &&
                EpgSourceUrl == other.EpgSourceUrl
                &&
                EpgOffsetMinutes == other.EpgOffsetMinutes
                &&
                IsActive == other.IsActive
                &&
                SubscriptionExpiryDate == other.SubscriptionExpiryDate;
        }

        public override bool Equals(object? obj) => Equals(obj as IptvServiceAccount);

        public override int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(FriendlyName);
            hash.Add(Username);
            hash.Add(Password);
            hash.Add(ServiceUrl);
            hash.Add(ServiceType);
            hash.Add(EpgSourceUrl);
            hash.Add(EpgOffsetMinutes);
            hash.Add(IsActive);
            hash.Add(SubscriptionExpiryDate);
            return hash.ToHashCode();
        }

        public static bool operator ==(IptvServiceAccount? left, IptvServiceAccount? right) =>
            Equals(left, right);

        public static bool operator !=(IptvServiceAccount? left, IptvServiceAccount? right) =>
            !Equals(left, right);
    }
}
