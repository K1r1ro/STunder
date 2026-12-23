using Microsoft.EntityFrameworkCore;
using STunder.Data.Models;

namespace STunder.Data.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<UserTag> UserTags => Set<UserTag>();

    public DbSet<Questionnaire> Questionnaires => Set<Questionnaire>();
    public DbSet<QuestionnaireTag> QuestionnaireTags => Set<QuestionnaireTag>();
    public DbSet<Response> Responses => Set<Response>();

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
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
            entity.HasIndex(x => x.UserJournalId).IsUnique().HasDatabaseName("ux_users_user_journal_id");
            entity.Property(x => x.RoleUser).HasColumnName("role_user");
            entity.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(50).IsRequired();
            entity.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(50).IsRequired();
            entity.Property(x => x.MiddleName).HasColumnName("middle_name").HasMaxLength(50);
            entity.Property(x => x.IsOnline).HasColumnName("is_online");
            entity.Property(x => x.Group).HasColumnName("group").HasMaxLength(32).IsRequired();
            entity.Property(x => x.AvatarUrl).HasColumnName("avatar_url").HasColumnType("longtext");
            entity.Property(x => x.Cohort).HasColumnName("cohort").HasMaxLength(50).IsRequired();
            entity.Property(x => x.BirthDate).HasColumnName("birth_date").HasColumnType("date");
            entity.Property(x => x.Age).HasColumnName("age");
            entity.Property(x => x.Gender).HasColumnName("gender");
            entity.Property(x => x.Branch).HasColumnName("branch").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("Tags");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.NameTag).HasColumnName("name_tag").HasMaxLength(50).IsRequired();

            entity.HasIndex(x => x.NameTag)
                  .IsUnique()
                  .HasDatabaseName("ux_tags_name_tag");
        });

        modelBuilder.Entity<UserTag>(entity =>
        {
            entity.ToTable("User_tags");
            entity.HasKey(x => new { x.UserId, x.TagId });
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.TagId).HasColumnName("tag_id");
            entity.HasOne(x => x.User).WithMany(x => x.UserTags)
                  .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Tag).WithMany(x => x.UserTags)
                  .HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Questionnaire>(entity =>
        {
            entity.ToTable("Questionnaires");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.OwnerId).HasColumnName("owner_id");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
            entity.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            entity.Property(x => x.Deadline).HasColumnName("deadline").HasColumnType("date");
            entity.Property(x => x.EventName).HasColumnName("event_name").HasMaxLength(100);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");

            entity.HasOne(x => x.Owner).WithMany(x => x.Questionnaires)
                  .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.OwnerId);
        });

        modelBuilder.Entity<QuestionnaireTag>(entity =>
        {
            entity.ToTable("Questionnaire_tags");
            entity.HasKey(x => new { x.QuestionnaireId, x.TagId });
            entity.Property(x => x.QuestionnaireId).HasColumnName("questionnaire_id");
            entity.Property(x => x.TagId).HasColumnName("tag_id");
            entity.HasOne(x => x.Questionnaire).WithMany(x => x.QuestionnaireTags)
                  .HasForeignKey(x => x.QuestionnaireId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Tag).WithMany(x => x.QuestionnaireTags)
                  .HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Response>(entity =>
        {
            entity.ToTable("Responses");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.QuestionnaireId).HasColumnName("questionnaire_id");
            entity.Property(x => x.CandidateId).HasColumnName("candidate_id");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
            entity.Property(x => x.DecidedAt).HasColumnName("decided_at").HasColumnType("datetime(6)");
            entity.Property(x => x.GroupId).HasColumnName("group_id");

            entity.HasIndex(x => new { x.QuestionnaireId, x.CandidateId })
                  .IsUnique()
                  .HasDatabaseName("ux_responses_questionnaire_candidate");

            entity.HasOne(x => x.Questionnaire).WithMany(x => x.Responses)
                  .HasForeignKey(x => x.QuestionnaireId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Candidate).WithMany(x => x.Responses)
                  .HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.PersonalGroup).WithMany()
                  .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.ToTable("Groups");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.QuestionnaireId).HasColumnName("questionnaire_id");
            entity.Property(x => x.Type).HasColumnName("type").HasMaxLength(16).IsRequired();
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            entity.Property(x => x.LastMessageId).HasColumnName("last_message_id");
            entity.Property(x => x.IsOnline).HasColumnName("is_online");
            entity.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            entity.Property(x => x.IsHidden).HasColumnName("is_hidden");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");

            entity.HasOne(x => x.Questionnaire).WithMany(x => x.Groups)
                  .HasForeignKey(x => x.QuestionnaireId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.QuestionnaireId);
            entity.HasIndex(x => new { x.QuestionnaireId, x.Type });
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.ToTable("Group_members");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.GroupId).HasColumnName("group_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Role).HasColumnName("role");

            entity.HasOne(x => x.Group).WithMany(x => x.Members)
                  .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.User).WithMany(x => x.Memberships)
                  .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
            entity.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("Messages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.SentAt).HasColumnName("sent_at").HasColumnType("datetime(6)");
            entity.Property(x => x.GroupId).HasColumnName("group_id");
            entity.Property(x => x.SenderId).HasColumnName("sender_id");
            entity.Property(x => x.Text).HasColumnName("text").HasColumnType("longtext").IsRequired();

            entity.HasOne(x => x.Group).WithMany(x => x.Messages)
                  .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Sender).WithMany(x => x.Messages)
                  .HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.GroupId);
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
            entity.Property(x => x.IsRead).HasColumnName("is_read");
            // Существующие строки получат текущее время — миграция не упадёт из-за пустой даты.
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            entity.HasOne(x => x.User).WithMany(x => x.Notifications)
                  .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.UserId);
        });
    }
}