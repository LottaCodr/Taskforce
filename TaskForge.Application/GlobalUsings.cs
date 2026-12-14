// `TaskStatus`/`TaskPriority` collide with System.Threading.Tasks types imported
// by implicit usings. Aliases keep the domain vocabulary unambiguous.
global using TaskStatus = TaskForge.Domain.Enums.TaskStatus;
global using TaskPriority = TaskForge.Domain.Enums.TaskPriority;
global using ProjectRole = TaskForge.Domain.Enums.ProjectRole;
global using ValidationException = TaskForge.Application.Common.Exceptions.ValidationException;
