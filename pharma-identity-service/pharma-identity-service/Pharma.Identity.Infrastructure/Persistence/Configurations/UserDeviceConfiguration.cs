using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Infrastructure.Persistence.Configurations;

public class UserDeviceConfiguration : IEntityTypeConfiguration<UserDevice>
{
    public void Configure(EntityTypeBuilder<UserDevice> builder)
    {
        builder.ToTable("user_device", Constants.IdentityDatabaseSchema);

        builder.HasKey(userDevice => userDevice.UserDeviceId);

        builder.Property(userDevice => userDevice.UserDeviceId)
            .HasConversion(
                convertToProviderExpression: userDeviceId => userDeviceId.ToString(),
                convertFromProviderExpression: userDeviceId => Ulid.Parse(userDeviceId)
            )
            .HasMaxLength(26);
        
        builder.Property(userDevice => userDevice.UserId)
            .HasConversion(
                convertToProviderExpression: userId => userId.ToString(),
                convertFromProviderExpression: userId => Ulid.Parse(userId)
            )
            .HasMaxLength(26);
        
        builder.Property(userDevice => userDevice.DeviceId)
            .HasConversion(
                convertToProviderExpression: deviceId => deviceId.ToString(),
                convertFromProviderExpression: deviceId => Ulid.Parse(deviceId)
            )
            .HasMaxLength(26);
    }
}