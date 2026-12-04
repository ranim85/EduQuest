namespace EduQuest.Contracts;

// Wire enums are serialised as strings (JsonStringEnumConverter on both sides).

public enum Lang { Fr, En, Ar }

public enum AccountKind { Parent, Teacher, Admin }

public enum DifficultyMode { Easier = -1, Normal = 0, Harder = 1 }

public enum SubjectKind { Math, Language, Logic, Science, Mixed }

public enum SlotKind { Head, Back, Pet, Outfit, Trail }

public enum RarityKind { Common, Rare, Epic, Legendary }
