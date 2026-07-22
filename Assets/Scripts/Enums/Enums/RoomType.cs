using UnityEngine;

public enum RoomType 
{
    //RoomCategories : HALLWAY
    HALLWAY_STRAIGHT,
    DEAD_END,

    //RoomCategory : INTERSECTION
    INTERSECTION_FOUR_WAY,

    //RoomCategories : SMALL_ROOM 
    SMALL_ROOM,

    //RoomCategories : MEDIUM_ROOM
    MEDIUM_ROOM,

    //RoomCategories : BIG_ROOM
    BIG_ROOM
}

public enum RoomCategories
{
    //this enum is a way to group multiple types of RoomType in a single category

    HALLWAY,
    INTERSECTION,

    SMALL_ROOM,
    MEDIUM_ROOM,
    BIG_ROOM
}

