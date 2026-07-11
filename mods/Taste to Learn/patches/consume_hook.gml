                        ARI.mark_item_as_acquired(self.live_item.item_id);

                        if self.live_item.prototype.recipe != undefined
                            && ARI.recipe_unlocks[self.live_item.item_id] == false
                        {
                            ARI.unlock_recipe(self.live_item.item_id);
                        }
