
#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino


def SelDetailsInDoc():


    objs=rs.ObjectsByType(32768,True)

    if not objs:
        print("None Selected")


if __name__=="__main__":
    SelDetailsInDoc()
