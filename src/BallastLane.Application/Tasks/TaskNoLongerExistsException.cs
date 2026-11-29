namespace BallastLane.Application.Tasks;

public sealed class TaskNoLongerExistsException(Exception innerException)
    : Exception("The task no longer exists.", innerException);
