using Microsoft.EntityFrameworkCore;
using STunder.Data.Models;

namespace STunder.Data.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<UserTag> UserTags => Set<UserTag>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTag> ProjectTags => Set<ProjectTag>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Chat> Chats => Set<Chat>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserJournalId).HasColumnName("user_journal_id");
            entity.Property(x => x.RoleUser).HasColumnName("role_user");
            entity.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(50).IsRequired();
            entity.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(50).IsRequired();
            entity.Property(x => x.MiddleName).HasColumnName("middle_name").HasMaxLength(50).IsRequired();
            entity.Property(x => x.IsOnline).HasColumnName("is_online");
            entity.Property(x => x.Group).HasColumnName("group").HasColumnType("char(10)").IsRequired();
            entity.Property(x => x.AvatarUrl).HasColumnName("avatar_url").HasColumnType("longtext");
            entity.Property(x => x.Cohort).HasColumnName("cohort").HasMaxLength(50).IsRequired();
            entity.Property(x => x.BirthDate).HasColumnName("birth_date").HasColumnType("date");
            entity.Property(x => x.Age).HasColumnName("age");
            entity.Property(x => x.Gender).HasColumnName("gender");
            entity.Property(x => x.Branch).HasColumnName("branch").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(50);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("Tags");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.NameTag).HasColumnName("name_tag").HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<UserTag>(entity =>
        {
            entity.ToTable("User_tags");
            entity.HasKey(x => new { x.UserId, x.TagId });
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.TagId).HasColumnName("tag_id");
            entity.HasOne(x => x.User).WithMany(x => x.UserTags).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Tag).WithMany(x => x.UserTags).HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ImageUrl).HasColumnName("image_url").HasColumnType("longtext");
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
            entity.Property(x => x.Deadline).HasColumnName("deadline").HasColumnType("date");
            entity.Property(x => x.Event).HasColumnName("event").HasMaxLength(200);
            entity.HasOne(x => x.Owner).WithMany(x => x.Projects).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<ProjectTag>(entity =>
        {
            entity.ToTable("Project_tags");
            entity.HasKey(x => new { x.ProjectId, x.TagId });
            entity.Property(x => x.ProjectId).HasColumnName("project_id");
            entity.Property(x => x.TagId).HasColumnName("tag_id");
            entity.HasOne(x => x.Project).WithMany(x => x.ProjectTags).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Tag).WithMany(x => x.ProjectTags).HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.ToTable("Groups");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ProjectId).HasColumnName("project_id");
            entity.Property(x => x.MessageId).HasColumnName("message_id");
            entity.Property(x => x.IsOnline).HasColumnName("is_online");
            entity.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            entity.Property(x => x.IsHidden).HasColumnName("is_hidden");
            entity.Property(x => x.IsPersonal).HasColumnName("is_personal");
            entity.HasOne(x => x.Project).WithMany(x => x.Groups).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.ProjectId);
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.ToTable("Group_members");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.GroupId).HasColumnName("group_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Role).HasColumnName("role");
            entity.HasOne(x => x.Group).WithMany(x => x.Members).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.User).WithMany(x => x.Memberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
            entity.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<Chat>(entity =>
        {
            entity.ToTable("Chats");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.GroupId).HasColumnName("group_id");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            entity.Property(x => x.CreatedDate).HasColumnName("created_date").HasColumnType("datetime(6)");
            entity.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            entity.Property(x => x.LastMessageId).HasColumnName("last_message_id");
            entity.HasOne(x => x.Group).WithOne(x => x.Chat).HasForeignKey<Chat>(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.GroupId).IsUnique();
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("Messages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.SentAt).HasColumnName("sent_at").HasColumnType("datetime(6)");
            entity.Property(x => x.ChatId).HasColumnName("chat_id");
            entity.Property(x => x.SenderId).HasColumnName("sender_id");
            entity.Property(x => x.Text).HasColumnName("text").HasColumnType("longtext").IsRequired();
            entity.HasOne(x => x.Chat).WithMany(x => x.Messages).HasForeignKey(x => x.ChatId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Sender).WithMany(x => x.Messages).HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.ChatId);
            entity.HasIndex(x => x.SenderId);
            entity.HasIndex(x => x.SentAt);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Type).HasColumnName("type");
            entity.Property(x => x.Payload).HasColumnName("payload").HasColumnType("json").IsRequired();
            entity.HasOne(x => x.User).WithMany(x => x.Notifications).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.UserId);
        });
    }
}