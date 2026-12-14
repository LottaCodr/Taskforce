// `TaskStatus` and `TaskPriority` collide with System.Threading.Tasks types that
// are pulled in by implicit usings. Aliases keep the domain vocabulary explicit.
global using TaskStatus = TaskForge.Domain.Enums.TaskStatus;
global using TaskPriority = TaskForge.Domain.Enums.TaskPriority;
global using ProjectRole = TaskForge.Domain.Enums.ProjectRole;
