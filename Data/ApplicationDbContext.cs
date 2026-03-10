using Microsoft.EntityFrameworkCore;
using IT15_HotelSafe.Models;

namespace IT15_HotelSafe.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
	public DbSet<User> Users_HotelSafe { get; set; }
	public DbSet<Location> Locations { get; set; }
	public DbSet<Equipment> Equipment { get; set; }
	public DbSet<Maintenance> Maintenance { get; set; }
	public DbSet<SafetyEquipment> SafetyEquipment { get; set; }
	public DbSet<Inspection> Inspections { get; set; }
	public DbSet<Compliance> Compliance { get; set; }
	public DbSet<Certificate> Certificates { get; set; }
	public DbSet<Incident> Incidents { get; set; }
	public DbSet<Audit> Audits { get; set; }
	public DbSet<Notification> Notifications { get; set; }
	public DbSet<Comment> Comments { get; set; }
	public DbSet<EquipmentPriceRange> EquipmentPriceRanges { get; set; }

	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);

		// ── Global query filters for soft delete ──
		builder.Entity<Equipment>().HasQueryFilter(e => !e.IsDeleted);
		builder.Entity<Maintenance>().HasQueryFilter(m => !m.IsDeleted);
		builder.Entity<Inspection>().HasQueryFilter(i => !i.IsDeleted);
		builder.Entity<Incident>().HasQueryFilter(i => !i.IsDeleted);
		builder.Entity<Audit>().HasQueryFilter(a => !a.IsDeleted);
		builder.Entity<Compliance>().HasQueryFilter(c => !c.IsDeleted);
		builder.Entity<Certificate>().HasQueryFilter(c => !c.IsDeleted);

		// User unique constraints
		builder.Entity<User>()
			.HasIndex(u => u.Username)
			.IsUnique();
		builder.Entity<User>()
			.HasIndex(u => u.Email)
			.IsUnique();

		// Equipment serial number unique
		builder.Entity<Equipment>()
			.HasIndex(e => e.SerialNumber)
			.IsUnique()
			.HasFilter("[SerialNumber] IS NOT NULL");

		// Certificate number unique
		builder.Entity<Certificate>()
			.HasIndex(c => c.CertificateNumber)
			.IsUnique();

		// SafetyEquipment one-to-one with Equipment
		builder.Entity<SafetyEquipment>()
			.HasIndex(se => se.EquipmentID)
			.IsUnique();

		// Location -> Equipment (one-to-many)
		builder.Entity<Equipment>()
			.HasOne(e => e.Location)
			.WithMany(l => l.Equipment)
			.HasForeignKey(e => e.LocationID)
			.OnDelete(DeleteBehavior.Restrict);

		// Equipment -> Maintenance (one-to-many)
		builder.Entity<Maintenance>()
			.HasOne(m => m.Equipment)
			.WithMany(e => e.Maintenance)
			.HasForeignKey(m => m.EquipmentID)
			.OnDelete(DeleteBehavior.Restrict);

		// User -> Maintenance (one-to-many)
		builder.Entity<Maintenance>()
			.HasOne(m => m.AssignedUser)
			.WithMany(u => u.Maintenance)
			.HasForeignKey(m => m.AssignedTo)
			.OnDelete(DeleteBehavior.Restrict);

		// Equipment -> SafetyEquipment (one-to-one)
		builder.Entity<SafetyEquipment>()
			.HasOne(se => se.Equipment)
			.WithOne(e => e.SafetyEquipment)
			.HasForeignKey<SafetyEquipment>(se => se.EquipmentID)
			.OnDelete(DeleteBehavior.Restrict);

		// Equipment -> Inspections (one-to-many)
		builder.Entity<Inspection>()
			.HasOne(i => i.Equipment)
			.WithMany(e => e.Inspections)
			.HasForeignKey(i => i.EquipmentID)
			.OnDelete(DeleteBehavior.Restrict);

		// User -> Inspections (one-to-many)
		builder.Entity<Inspection>()
			.HasOne(i => i.Inspector)
			.WithMany(u => u.Inspections)
			.HasForeignKey(i => i.InspectedBy)
			.OnDelete(DeleteBehavior.Restrict);

		// Compliance -> Certificates (one-to-many)
		builder.Entity<Certificate>()
			.HasOne(c => c.Compliance)
			.WithMany(co => co.Certificates)
			.HasForeignKey(c => c.ComplianceID)
			.OnDelete(DeleteBehavior.Restrict);

		// Location -> Incidents (one-to-many)
		builder.Entity<Incident>()
			.HasOne(i => i.Location)
			.WithMany(l => l.Incidents)
			.HasForeignKey(i => i.LocationID)
			.OnDelete(DeleteBehavior.Restrict);

		// Equipment -> Incidents (one-to-many)
		builder.Entity<Incident>()
			.HasOne(i => i.Equipment)
			.WithMany(e => e.Incidents)
			.HasForeignKey(i => i.EquipmentID)
			.OnDelete(DeleteBehavior.Restrict);

		// User -> Incidents (one-to-many)
		builder.Entity<Incident>()
			.HasOne(i => i.Reporter)
			.WithMany(u => u.Incidents)
			.HasForeignKey(i => i.ReportedBy)
			.OnDelete(DeleteBehavior.Restrict);

		// User -> Audits (one-to-many)
		builder.Entity<Audit>()
			.HasOne(a => a.Auditor)
			.WithMany(u => u.Audits)
			.HasForeignKey(a => a.AuditorID)
			.OnDelete(DeleteBehavior.Restrict);

		// User -> Notifications (one-to-many)
		builder.Entity<Notification>()
			.HasOne(n => n.User)
			.WithMany(u => u.Notifications)
			.HasForeignKey(n => n.UserID)
			.OnDelete(DeleteBehavior.Restrict);

		// ── DeletedBy relationships ──
		builder.Entity<Equipment>()
			.HasOne(e => e.DeletedByUser)
			.WithMany()
			.HasForeignKey(e => e.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Maintenance>()
			.HasOne(m => m.DeletedByUser)
			.WithMany()
			.HasForeignKey(m => m.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Inspection>()
			.HasOne(i => i.DeletedByUser)
			.WithMany()
			.HasForeignKey(i => i.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Incident>()
			.HasOne(i => i.DeletedByUser)
			.WithMany()
			.HasForeignKey(i => i.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Audit>()
			.HasOne(a => a.DeletedByUser)
			.WithMany()
			.HasForeignKey(a => a.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Compliance>()
			.HasOne(c => c.DeletedByUser)
			.WithMany()
			.HasForeignKey(c => c.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Certificate>()
			.HasOne(c => c.DeletedByUser)
			.WithMany()
			.HasForeignKey(c => c.DeletedBy)
			.OnDelete(DeleteBehavior.Restrict);

		// ── EquipmentPriceRange configuration ──
		builder.Entity<EquipmentPriceRange>()
			.HasOne(ep => ep.UpdatedByUser)
			.WithMany()
			.HasForeignKey(ep => ep.UpdatedBy)
			.OnDelete(DeleteBehavior.Restrict);

		// ── Comment configuration ──
		builder.Entity<Comment>()
			.HasOne(c => c.Author)
			.WithMany()
			.HasForeignKey(c => c.AuthorID)
			.OnDelete(DeleteBehavior.Restrict);

		builder.Entity<Comment>()
			.HasIndex(c => new { c.EntityType, c.EntityID });

		builder.Entity<EquipmentPriceRange>()
			.HasIndex(ep => ep.Category);

		builder.Entity<EquipmentPriceRange>()
			.HasIndex(ep => ep.EquipmentType);

		builder.Entity<EquipmentPriceRange>()
			.ToTable(t => t.HasCheckConstraint("CK_EquipmentPriceRanges_PriceRange", "[MinPrice] <= [MaxPrice]"));
	}
}