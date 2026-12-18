// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class SubscriptionInfo : IEquatable<SubscriptionInfo>
    {
        public required string Name { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsActive { get; set; }

        public bool Equals(SubscriptionInfo? other)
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
                Name == other.Name
                &&
                ExpiryDate == other.ExpiryDate
                &&
                IsActive == other.IsActive;
        }

        public override bool Equals(object? obj) => Equals(obj as SubscriptionInfo);

        public override int GetHashCode() => HashCode.Combine(Name, ExpiryDate, IsActive);

        public static bool operator ==(SubscriptionInfo? left, SubscriptionInfo? right) => Equals(left, right);

        public static bool operator !=(SubscriptionInfo? left, SubscriptionInfo? right) => !Equals(left, right);
    }
}
