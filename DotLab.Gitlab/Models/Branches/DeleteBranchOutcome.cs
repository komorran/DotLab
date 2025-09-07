namespace DotLab.Gitlab.Models.Branches;

public enum DeleteBranchOutcome
{
    Deleted, // 204
    NotFound, // 404
    ProtectedOrDefault, // 400 (нельзя удалить default/protected)
    Forbidden, // 403
    UnknownError
}