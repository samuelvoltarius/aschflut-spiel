namespace Aschflut {
// Visual identity is derived solely from the already persisted item ID.
// It carries no gameplay effect and remains identical on transfer or reload.
public static class Ruestungsmuster {
 public static int Von(Fund fund)=>fund==null?0:(int)((uint)fund.id%4u);
}
}
