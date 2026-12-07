using System.Xml.Linq;

namespace Animal.UnitTests.Architecture
{
    // Enforces the one-way dependency rules from the project's .csproj files, so a wrong reference fails CI
    // instead of slipping through review: Client -(HTTP only)-> Api -> Data -> Domain.
    public class LayerDependencyTests
    {
        private static readonly string SrcFolder = Path.Combine(FindRepoRoot(), "src");

        [Fact]
        public void Domain_HasNoProjectOrPackageReferences()
        {
            Assert.Empty(ProjectReferences("Animal.Domain"));
            Assert.Empty(PackageReferences("Animal.Domain"));
        }

        [Fact]
        public void Data_ReferencesOnlyDomain()
        {
            Assert.Equal(["Animal.Domain"], ProjectReferences("Animal.Data"));
        }

        [Fact]
        public void Data_DoesNotUseAspNetCore()
        {
            Assert.DoesNotContain(PackageReferences("Animal.Data"), p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
            Assert.Equal("Microsoft.NET.Sdk", Sdk("Animal.Data"));
        }

        [Fact]
        public void Api_ReferencesDataAndDomain_ButNotTheClient()
        {
            // Contracts, Security and ServiceDefaults are shared by every service (Milestone 5, D2), not layers.
            Assert.Equal(
                ["Animal.Contracts", "Animal.Data", "Animal.Domain", "Animal.Security", "Animal.ServiceDefaults"],
                ProjectReferences("Animal.API"));
        }

        // The client may only use the API's HTTP endpoints, never its assemblies or the database.
        // Its only project reference is the shared Aspire setup.
        [Fact]
        public void Client_ReferencesOnlyServiceDefaults()
        {
            Assert.Equal(["Animal.ServiceDefaults"], ProjectReferences("Animal.Client"));
            Assert.DoesNotContain(PackageReferences("Animal.Client"), p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        }

        // The shared DTOs carry no logic: no project and no package, so a service can use them
        // without depending on another service's Domain or on EF Core.
        [Fact]
        public void Contracts_HaveNoReferences()
        {
            Assert.Empty(ProjectReferences("Animal.Contracts"));
            Assert.Empty(PackageReferences("Animal.Contracts"));
        }

        // Shared token validation must not depend on any service, its data or EF Core.
        [Fact]
        public void Security_ReferencesNoProject_AndNoEntityFramework()
        {
            Assert.Empty(ProjectReferences("Animal.Security"));
            Assert.DoesNotContain(PackageReferences("Animal.Security"), p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        }

        // Service defaults are shared by every service, so they must not depend on any of them.
        [Fact]
        public void ServiceDefaults_ReferencesNoOtherProject()
        {
            Assert.Empty(ProjectReferences("Animal.ServiceDefaults"));
        }

        // Adoptions service (WI-5): the Milestone 3 layering holds inside the service, and it never references
        // another service's projects. Catalog and Users are reached over HTTP only (D2, D4).
        [Fact]
        public void AdoptionsDomain_HasNoProjectOrPackageReferences()
        {
            Assert.Empty(ProjectReferences("Animal.Adoptions.Domain"));
            Assert.Empty(PackageReferences("Animal.Adoptions.Domain"));
        }

        [Fact]
        public void AdoptionsData_ReferencesOnlyAdoptionsDomain_AndNotAspNetCore()
        {
            Assert.Equal(["Animal.Adoptions.Domain"], ProjectReferences("Animal.Adoptions.Data"));
            Assert.DoesNotContain(PackageReferences("Animal.Adoptions.Data"), p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
            Assert.Equal("Microsoft.NET.Sdk", Sdk("Animal.Adoptions.Data"));
        }

        [Fact]
        public void AdoptionsApi_ReferencesOnlyItsOwnLayersAndTheSharedProjects()
        {
            Assert.Equal(
                ["Animal.Adoptions.Data", "Animal.Adoptions.Domain", "Animal.Contracts", "Animal.Security", "Animal.ServiceDefaults"],
                ProjectReferences("Animal.Adoptions.Api"));
        }

        // Catalog service (WI-3): pets and shelters. The Milestone 3 layering holds inside the service.
        [Fact]
        public void CatalogDomain_HasNoProjectOrPackageReferences()
        {
            Assert.Empty(ProjectReferences("Animal.Catalog.Domain"));
            Assert.Empty(PackageReferences("Animal.Catalog.Domain"));
        }

        [Fact]
        public void CatalogData_ReferencesOnlyCatalogDomain_AndNotAspNetCore()
        {
            Assert.Equal(["Animal.Catalog.Domain"], ProjectReferences("Animal.Catalog.Data"));
            Assert.DoesNotContain(PackageReferences("Animal.Catalog.Data"), p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
            Assert.Equal("Microsoft.NET.Sdk", Sdk("Animal.Catalog.Data"));
        }

        [Fact]
        public void CatalogApi_ReferencesOnlyItsOwnLayersAndTheSharedProjects()
        {
            Assert.Equal(
                ["Animal.Catalog.Data", "Animal.Catalog.Domain", "Animal.Contracts", "Animal.Security", "Animal.ServiceDefaults"],
                ProjectReferences("Animal.Catalog.Api"));
        }

        // The Users service keeps the Milestone 3 rules inside its own three projects (WI-4).
        [Fact]
        public void UsersDomain_HasNoProjectOrPackageReferences()
        {
            Assert.Empty(ProjectReferences("Animal.Users.Domain"));
            Assert.Empty(PackageReferences("Animal.Users.Domain"));
        }

        [Fact]
        public void UsersData_ReferencesOnlyUsersDomain()
        {
            Assert.Equal(["Animal.Users.Domain"], ProjectReferences("Animal.Users.Data"));
        }

        [Fact]
        public void UsersData_DoesNotUseAspNetCore()
        {
            Assert.DoesNotContain(PackageReferences("Animal.Users.Data"), p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
            Assert.Equal("Microsoft.NET.Sdk", Sdk("Animal.Users.Data"));
        }

        // The Users API may use its own layers and the shared projects, but never another service's projects.
        [Fact]
        public void UsersApi_ReferencesItsOwnLayersAndSharedProjects()
        {
            Assert.Equal(
                ["Animal.Contracts", "Animal.Security", "Animal.ServiceDefaults", "Animal.Users.Data", "Animal.Users.Domain"],
                ProjectReferences("Animal.Users.Api"));
        }

        private static XDocument LoadProject(string name) =>
            XDocument.Load(Path.Combine(SrcFolder, name, name + ".csproj"));

        private static string? Sdk(string name) => LoadProject(name).Root?.Attribute("Sdk")?.Value;

        private static List<string> ProjectReferences(string name) =>
            LoadProject(name).Descendants("ProjectReference")
                .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
                .Order()
                .ToList();

        private static List<string> PackageReferences(string name) =>
            LoadProject(name).Descendants("PackageReference")
                .Select(r => r.Attribute("Include")!.Value)
                .ToList();

        // Walks up from the test's bin folder until it finds the folder that holds src/ and the solution.
        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Team-5-Web-Programming.slnx")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new InvalidOperationException("Could not find the repository root from " + AppContext.BaseDirectory);
        }
    }
}
